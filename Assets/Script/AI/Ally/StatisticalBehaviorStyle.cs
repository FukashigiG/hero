using UnityEngine;

/// <summary>
/// 「いつ・どうやるか」を、プレイログから作った参加者1人分の癖で決める（定量評価の「ハイブリッド」条件）。
/// 段階的に置き換えているため、いまは回避・攻撃・間合いが癖に従い、回復は代わりの Style に任せる
/// </summary>
public class StatisticalBehaviorStyle : IAllyBehaviorStyle
{
    // 攻撃の場面。主力の攻撃（連続攻撃できる技）をすぐ出せるかで、攻撃するまでの時間も選ぶ技も大きく変わる
    private enum AttackState
    {
        MainReady,
        Combo,
        MainCooldown
    }

    private const string NamePrefix = "Statistical_";

    // EvadeNode は避け始めてから逃げる向きへ向き、次のフレームに押すため、その分だけ早く避け始めさせる（秒）。
    // テストプレイのログで測った遅れ。補正しないと、攻撃の直前に避ける癖が間に合わなくなる
    private const float RollPressLag = 0.05f;

    // AttackNode も、攻撃を決めてから押すまでにフレームを使う（秒）。BTのみ条件のログで測った遅れ
    private const float AttackPressLag = 0.06f;

    // 攻撃技を選ぶときの距離の区切り（m）。Analysis/playlog/model.py の DISTANCE_BANDS と同じ値にする
    private const float NearDistance = 2.5f;
    private const float MidDistance = 6f;

    // 前回の呼び出しからこの時間（秒）以上空いたら、間に別の行動をしていたとみなす
    private const float ContinuousInterval = 0.1f;

    private const int NoBossAction = -1;

    private readonly PersonaProfile _persona;
    private readonly IAllyBehaviorStyle _fallback;
    private readonly System.Random _random;
    private readonly KeepDistancePlanner _distancePlanner;

    // 攻撃するかを決めたボスの技。技1回につき1度だけ抽選するために覚えておく
    private int _decidedBossActionId = NoBossAction;
    private bool _attacksDuringBossAction;

    // 遠く離れている間に、そこから攻撃するかを決めたか。離れるたびに1度だけ抽選するために覚えておく
    private bool _hasDecidedFarAttack;
    private bool _attacksFromFar;

    // ボスへ攻めに行っている途中か。攻撃するか、攻撃が届く距離に入ると終わる
    private bool _isEngaging;
    private float _lastEngageTime;

    // 続きを出すか・別の技を使うかを待っている場面と、待ち終わる時刻。待っていなければ MainReady
    private AttackState _waitingState = AttackState.MainReady;
    private float _waitEndTime;
    private float _lastWaitTime;
    private bool _wasBossActingInWait;

    // 技を選ぶ前に待ったか。待った時間がためらいにあたるため、選んだあとに重ねてためらわない
    private bool _hasWaitedForChoice;

    // 選んだチャージ技が、いまの位置から届くために必要なチャージ時間（秒）
    private float _minChargeDuration;

    /// <param name="persona">使う癖</param>
    /// <param name="fallback">まだ癖に置き換えていない判断と、データに無い技への対応を任せる先</param>
    /// <param name="random">抽選に使う乱数</param>
    public StatisticalBehaviorStyle(PersonaProfile persona, IAllyBehaviorStyle fallback, System.Random random)
    {
        _persona = persona;
        _fallback = fallback;
        _random = random;
        _distancePlanner = new KeepDistancePlanner(persona, random);

        // 誰の癖で動いたかをログの ai_type に残す
        Name = NamePrefix + persona.Name;
    }

    public string Name { get; }

    public EvadePlan PlanEvade(BattleSituation situation, WarningState warning)
    {
        int bossActionId = situation.BossActionId;

        if (!_persona.TryGetBossActionRates(bossActionId, out PersonaBossActionRates rates)
            || !_persona.TryGetTiming(PersonaTimingKind.EvadeRoll, bossActionId, out QuantileCurve rollTiming)
            || !_persona.TryGetTiming(PersonaTimingKind.EvadeWalk, out QuantileCurve walkTiming))
        {
            return _fallback.PlanEvade(situation, warning);
        }

        float choice = NextRate();
        if (choice < rates.RollRate)
        {
            float delay = rollTiming.Evaluate(NextRate()) - RollPressLag;
            return new EvadePlan(EvadeMethod.Roll, Mathf.Max(delay, 0f));
        }

        if (choice < rates.RollRate + rates.WalkRate) return new EvadePlan(EvadeMethod.Walk, walkTiming.Evaluate(NextRate()));

        return new EvadePlan(EvadeMethod.None, 0f);
    }

    // 攻めるのは、攻撃が届く距離にいるか、攻めに行くと決めたときだけ。離れて戦う癖なら、攻める回数も減る
    public bool AllowsAttack(BattleSituation situation, AllySkillSet skills)
    {
        bool isFarAttack = DecidesFarAttack(situation);
        bool isInReach = GetBossDistance(situation) <= GetMaxAttackDistance(situation, skills);
        UpdateEngaging(situation, isInReach);

        if (!AllowsAttackByBossAction(situation, skills)) return false;

        // 溜めている途中で気が変わっても、溜めた分は撃ち切る
        if (situation.IsSelfCharging) return true;

        return isFarAttack || isInReach || _isEngaging;
    }

    public bool KeepsDistance(BattleSituation situation)
    {
        return true;
    }

    public Vector3 GetKeepDistanceMove(BattleSituation situation, float maxDistance = float.PositiveInfinity)
    {
        return _distancePlanner.GetMove(situation, maxDistance);
    }

    // ボスに隙があるときは攻めてよく、技の最中は癖の割合で攻める。打ち切りを繰り返さないよう、技1回につき1度だけ決める
    private bool AllowsAttackByBossAction(BattleSituation situation, AllySkillSet skills)
    {
        int bossActionId = situation.BossActionId;

        if (bossActionId == NoBossAction)
        {
            _decidedBossActionId = NoBossAction;
            return _fallback.AllowsAttack(situation, skills);
        }

        if (!_persona.TryGetBossActionRates(bossActionId, out PersonaBossActionRates rates))
        {
            return _fallback.AllowsAttack(situation, skills);
        }

        if (bossActionId != _decidedBossActionId)
        {
            _decidedBossActionId = bossActionId;
            _attacksDuringBossAction = NextRate() < rates.AttackRate;
        }

        return _attacksDuringBossAction;
    }

    public int ChooseAttackSlot(BattleSituation situation, AllySkillSet skills)
    {
        _minChargeDuration = 0f;
        _hasWaitedForChoice = false;

        AttackState state = GetAttackState(situation, skills);

        // 攻撃が届かない所からは、クールタイムが明けるのを待たずに近づき始める
        bool approaches = !_attacksFromFar && GetBossDistance(situation) > GetMaxAttackDistance(situation, skills);

        if (state == AttackState.MainReady || (state == AttackState.MainCooldown && approaches))
        {
            _waitingState = AttackState.MainReady;
            return ChooseWithoutWait(situation, skills, !approaches);
        }

        if (!HasWaited(situation, state)) return AllySkillSet.NoSlot;

        _waitingState = AttackState.MainReady;
        _hasWaitedForChoice = true;
        if (state == AttackState.Combo && NextRate() < _persona.ComboRate) return skills.MainAttackSlot;

        // 選んだ技が使えなければ、もう一度待つ。使える技だけから選ぶと、主力の攻撃を待つ間に、
        // めったに使わない技（チャージなど）ばかり出してしまう
        if (!TryDrawAttackSlot(situation, skills, false, false, out int slot)) return AllySkillSet.NoSlot;
        if (!skills.IsReady(slot, situation)) return AllySkillSet.NoSlot;

        _minChargeDuration = GetMinChargeDuration(situation, skills, slot);
        return slot;
    }

    public float GetAttackHesitation(BattleSituation situation)
    {
        if (_hasWaitedForChoice) return 0f;

        PersonaTimingKind kind = GetHesitationKind(AttackState.MainReady, situation.BossActionId != NoBossAction);
        float hesitation = SampleOrDefault(kind, _fallback.GetAttackHesitation(situation));
        return Mathf.Max(hesitation - AttackPressLag, 0f);
    }

    public float GetChargeDuration(BattleSituation situation, int slot)
    {
        float duration = SampleOrDefault(PersonaTimingKind.Charge, _fallback.GetChargeDuration(situation, slot));
        return Mathf.Max(duration, _minChargeDuration);
    }

    public float GetHealSeekHpRate(BattleSituation situation)
    {
        return _fallback.GetHealSeekHpRate(situation);
    }

    public Vector3 ApplyMoveStyle(Vector3 desiredMove, BattleSituation situation)
    {
        return _fallback.ApplyMoveStyle(desiredMove, situation);
    }

    private static AttackState GetAttackState(BattleSituation situation, AllySkillSet skills)
    {
        if (skills.MainAttackSlot == AllySkillSet.NoSlot) return AttackState.MainReady;

        ActionSlotState main = situation.ActionSlots[skills.MainAttackSlot];
        if (main.CanCombo) return AttackState.Combo;
        return main.RemainingCooltime > 0f ? AttackState.MainCooldown : AttackState.MainReady;
    }

    // 主力の攻撃がすぐ使えるとき（近づく間に使えるようになるときも含む）に技を選ぶ
    private int ChooseWithoutWait(BattleSituation situation, AllySkillSet skills, bool isInReach)
    {
        // 主力の攻撃が使えるため、使える技だけから選んでも、めったに使わない技に偏らない
        bool onlyUsable = isInReach && !_attacksFromFar;
        if (!TryDrawAttackSlot(situation, skills, true, onlyUsable, out int slot)) return _fallback.ChooseAttackSlot(situation, skills);

        // 遠くから攻撃するつもりだった技が使えなければ、あきらめて近づくかどうかを決め直す
        if (_attacksFromFar && !skills.IsReady(slot, situation))
        {
            _attacksFromFar = false;
            return AllySkillSet.NoSlot;
        }

        _minChargeDuration = GetMinChargeDuration(situation, skills, slot);
        return slot;
    }

    // この場面で攻撃するまでの時間を待ち終えたか。時間は、場面が変わるか、ボスが技を始める・終えるか、
    // 間に別の行動をするたびに引き直す
    private bool HasWaited(BattleSituation situation, AttackState state)
    {
        bool isBossActing = situation.BossActionId != NoBossAction;
        bool isContinuing = state == _waitingState
            && isBossActing == _wasBossActingInWait
            && situation.Time - _lastWaitTime <= ContinuousInterval;
        _lastWaitTime = situation.Time;

        if (!isContinuing)
        {
            _waitingState = state;
            _wasBossActingInWait = isBossActing;
            _waitEndTime = situation.Time + Mathf.Max(SampleOrDefault(GetHesitationKind(state, isBossActing), 0f) - AttackPressLag, 0f);
        }

        return situation.Time >= _waitEndTime;
    }

    private static PersonaTimingKind GetHesitationKind(AttackState state, bool isBossActing)
    {
        switch (state)
        {
            case AttackState.Combo:
                return isBossActing ? PersonaTimingKind.ComboHesitationActing : PersonaTimingKind.ComboHesitation;

            case AttackState.MainCooldown:
                return isBossActing ? PersonaTimingKind.CooldownHesitationActing : PersonaTimingKind.CooldownHesitation;

            default:
                return isBossActing ? PersonaTimingKind.AttackHesitationActing : PersonaTimingKind.AttackHesitation;
        }
    }

    // 癖の割合で技を選ぶ。この状況のデータが無ければ false
    private bool TryDrawAttackSlot(BattleSituation situation, AllySkillSet skills, bool isMainReady, bool onlyUsable, out int slot)
    {
        slot = AllySkillSet.NoSlot;
        var attackSlots = skills.AttackSlots;

        float total = 0f;
        for (int i = 0; i < attackSlots.Count; i++)
        {
            total += GetShare(situation, skills, attackSlots[i], isMainReady, onlyUsable);
        }

        if (total <= 0f) return false;

        float choice = NextRate() * total;
        for (int i = 0; i < attackSlots.Count; i++)
        {
            float share = GetShare(situation, skills, attackSlots[i], isMainReady, onlyUsable);
            if (share <= 0f) continue;

            // 端数で最後まで外れた場合も選べるよう、割合のある技を候補に残しておく
            slot = attackSlots[i];
            choice -= share;
            if (choice < 0f) break;
        }

        return true;
    }

    private float GetShare(BattleSituation situation, AllySkillSet skills, int slot, bool isMainReady, bool onlyUsable)
    {
        if (onlyUsable && !skills.IsReady(slot, situation)) return 0f;

        bool isBossActing = situation.BossActionId != NoBossAction;
        return _persona.GetAttackShare(GetChoiceBand(situation), isBossActing, isMainReady, skills.GetData(slot).ID);
    }

    // 遠くにいても、たいていは近づいてから攻撃するため、近づくと決めたら Mid の割合で技を選ぶ
    private AttackDistanceBand GetChoiceBand(BattleSituation situation)
    {
        AttackDistanceBand band = GetDistanceBand(situation);
        if (band != AttackDistanceBand.Far) return band;

        return _attacksFromFar ? AttackDistanceBand.Far : AttackDistanceBand.Mid;
    }

    // ボスに隙がある間、癖の頻度で攻めに行くと決める。フレームの長さで結果が変わらないよう、経過時間から確率を求める
    private void UpdateEngaging(BattleSituation situation, bool isInReach)
    {
        float elapsed = situation.Time - _lastEngageTime;
        _lastEngageTime = situation.Time;

        if (isInReach || situation.IsSelfActing || situation.IsSelfCharging)
        {
            _isEngaging = false;
            return;
        }

        // 回避などで呼ばれなかった時間は、攻めに行くか迷っていた時間に含めない
        bool isHesitating = situation.BossActionId == NoBossAction && situation.IsSelfActable && elapsed <= ContinuousInterval;
        if (_isEngaging || !isHesitating) return;

        _isEngaging = NextRate() < 1f - Mathf.Exp(-_persona.EngagePerSecond * elapsed);
    }

    // 遠くから攻撃するか。遠く離れるたびに1度だけ決め、1回攻撃したら終える
    private bool DecidesFarAttack(BattleSituation situation)
    {
        if (GetDistanceBand(situation) != AttackDistanceBand.Far)
        {
            _hasDecidedFarAttack = false;
            _attacksFromFar = false;
        }
        else if (!_hasDecidedFarAttack)
        {
            _hasDecidedFarAttack = true;
            _attacksFromFar = NextRate() < _persona.FarAttackRate;
        }
        else if (situation.IsSelfCharging || situation.IsSelfActing)
        {
            _attacksFromFar = false;
        }

        return _attacksFromFar;
    }

    // 踏み込む距離が溜め具合で変わるチャージ技を除いた、攻撃が届く最大の距離（中心どうし）
    private static float GetMaxAttackDistance(BattleSituation situation, AllySkillSet skills)
    {
        float maxReach = 0f;
        var attackSlots = skills.AttackSlots;

        for (int i = 0; i < attackSlots.Count; i++)
        {
            ActionData data = skills.GetData(attackSlots[i]);
            if (data.ActClassInfo.UsageType == ActionUsageType.Charge) continue;

            maxReach = Mathf.Max(maxReach, data.Reach);
        }

        return maxReach + situation.BossRadius;
    }

    // 人は離れたその場で溜め始める。短い溜めを選んだときに届く距離まで歩かせると、
    // 人がほとんど使わない近距離でチャージ技を使ってしまうため、届くまで溜めを延ばす
    private float GetMinChargeDuration(BattleSituation situation, AllySkillSet skills, int slot)
    {
        if (skills.GetData(slot).ActClassInfo.UsageType != ActionUsageType.Charge) return 0f;

        // 遠くから近づくと決めた場合は、その場で溜め始めない
        if (GetDistanceBand(situation) == AttackDistanceBand.Far && !_attacksFromFar) return 0f;

        return Mathf.Clamp01((GetBossDistance(situation) - situation.BossRadius) / skills.GetEffectiveReach(slot, 1f));
    }

    private static AttackDistanceBand GetDistanceBand(BattleSituation situation)
    {
        float distance = GetBossDistance(situation);

        if (distance < NearDistance) return AttackDistanceBand.Near;
        return distance < MidDistance ? AttackDistanceBand.Mid : AttackDistanceBand.Far;
    }

    private static float GetBossDistance(BattleSituation situation)
    {
        return AllyBrainContext.HorizontalOffset(situation.Self.Position, situation.Boss.Position).magnitude;
    }

    private float SampleOrDefault(PersonaTimingKind kind, float defaultValue)
    {
        return _persona.TryGetTiming(kind, out QuantileCurve curve) ? curve.Evaluate(NextRate()) : defaultValue;
    }

    private float NextRate()
    {
        return (float)_random.NextDouble();
    }
}
