using UnityEngine;

/// <summary>
/// 「いつ・どうやるか」を、プレイログから作った参加者1人分の癖で決める（定量評価の「ハイブリッド」条件）。
/// 段階的に置き換えているため、いまは回避と攻撃が癖に従い、回復と移動は代わりの Style に任せる
/// </summary>
public class StatisticalBehaviorStyle : IAllyBehaviorStyle
{
    private const string NamePrefix = "Statistical_";

    // EvadeNode は避け始めてから逃げる向きへ向き、次のフレームに押すため、その分だけ早く避け始めさせる（秒）。
    // テストプレイのログで測った遅れ。補正しないと、攻撃の直前に避ける癖が間に合わなくなる
    private const float RollPressLag = 0.05f;

    // AttackNode も、攻撃を決めてから押すまでにフレームを使う（秒）。BTのみ条件のログで測った遅れ
    private const float AttackPressLag = 0.06f;

    // 攻撃技を選ぶときの距離の区切り（m）。Analysis/playlog/model.py の DISTANCE_BANDS と同じ値にする
    private const float NearDistance = 2.5f;
    private const float MidDistance = 6f;

    private const int NoBossAction = -1;

    private readonly PersonaProfile _persona;
    private readonly IAllyBehaviorStyle _fallback;
    private readonly System.Random _random;

    // 攻撃するかを決めたボスの技。技1回につき1度だけ抽選するために覚えておく
    private int _decidedBossActionId = NoBossAction;
    private bool _attacksDuringBossAction;

    // 遠く離れている間に、そこから攻撃するかを決めたか。離れるたびに1度だけ抽選するために覚えておく
    private bool _hasDecidedFarAttack;
    private bool _attacksFromFar;

    // この時刻までは攻撃技を選び直さない
    private float _nextChoiceTime;

    // 選び直すために待ったか。待った時間がためらいにあたるため、選んだあとに重ねてためらわない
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

    // ボスに隙があるときは必ず攻め、技の最中は癖の割合で攻める。打ち切りを繰り返さないよう、技1回につき1度だけ決める
    public bool AllowsAttack(BattleSituation situation)
    {
        int bossActionId = situation.BossActionId;

        if (bossActionId == NoBossAction)
        {
            _decidedBossActionId = NoBossAction;
            return _fallback.AllowsAttack(situation);
        }

        if (!_persona.TryGetBossActionRates(bossActionId, out PersonaBossActionRates rates))
        {
            return _fallback.AllowsAttack(situation);
        }

        if (bossActionId != _decidedBossActionId)
        {
            _decidedBossActionId = bossActionId;
            _attacksDuringBossAction = NextRate() < rates.AttackRate;
        }

        return _attacksDuringBossAction;
    }

    // 選んだ技がクールタイム中なら、別の技で済ませずに少し待ってから選び直す。
    // 使える技だけから選ぶと、よく使う技を待つ間に、めったに使わない技（チャージなど）ばかり出してしまう
    public int ChooseAttackSlot(BattleSituation situation, AllySkillSet skills)
    {
        if (situation.Time < _nextChoiceTime) return AllySkillSet.NoSlot;

        _minChargeDuration = 0f;
        if (!TryDrawAttackSlot(situation, skills, out int slot)) return _fallback.ChooseAttackSlot(situation, skills);

        if (!skills.IsReady(slot, situation))
        {
            _nextChoiceTime = situation.Time + SampleOrDefault(PersonaTimingKind.AttackHesitation, 0f);
            _hasWaitedForChoice = true;
            return AllySkillSet.NoSlot;
        }

        _minChargeDuration = GetMinChargeDuration(situation, skills, slot);
        return slot;
    }

    public float GetAttackHesitation(BattleSituation situation)
    {
        if (_hasWaitedForChoice)
        {
            _hasWaitedForChoice = false;
            return 0f;
        }

        float hesitation = SampleOrDefault(PersonaTimingKind.AttackHesitation, _fallback.GetAttackHesitation(situation));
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

    // 使えるかどうかは見ずに、癖の割合だけで選ぶ。この状況のデータが無ければ false
    private bool TryDrawAttackSlot(BattleSituation situation, AllySkillSet skills, out int slot)
    {
        slot = AllySkillSet.NoSlot;

        AttackDistanceBand band = GetChoiceBand(situation);
        bool isBossActing = situation.BossActionId != NoBossAction;
        var attackSlots = skills.AttackSlots;

        float total = 0f;
        for (int i = 0; i < attackSlots.Count; i++)
        {
            total += _persona.GetAttackShare(band, isBossActing, skills.GetData(attackSlots[i]).ID);
        }

        if (total <= 0f) return false;

        float choice = NextRate() * total;
        for (int i = 0; i < attackSlots.Count; i++)
        {
            float share = _persona.GetAttackShare(band, isBossActing, skills.GetData(attackSlots[i]).ID);
            if (share <= 0f) continue;

            // 端数で最後まで外れた場合も選べるよう、割合のある技を候補に残しておく
            slot = attackSlots[i];
            choice -= share;
            if (choice < 0f) break;
        }

        return true;
    }

    // 遠くにいても、たいていは近づいてから攻撃するため、近づくと決めたら Mid の割合で技を選ぶ
    private AttackDistanceBand GetChoiceBand(BattleSituation situation)
    {
        AttackDistanceBand band = GetDistanceBand(situation);

        if (band != AttackDistanceBand.Far)
        {
            _hasDecidedFarAttack = false;
            return band;
        }

        if (!_hasDecidedFarAttack)
        {
            _hasDecidedFarAttack = true;
            _attacksFromFar = NextRate() < _persona.FarAttackRate;
        }

        return _attacksFromFar ? AttackDistanceBand.Far : AttackDistanceBand.Mid;
    }

    // 人は離れたその場で溜め始める。短い溜めを選んだときに届く距離まで歩かせると、
    // 人がほとんど使わない近距離でチャージ技を使ってしまうため、届くまで溜めを延ばす
    private float GetMinChargeDuration(BattleSituation situation, AllySkillSet skills, int slot)
    {
        if (skills.GetData(slot).ActClassInfo.UsageType != ActionUsageType.Charge) return 0f;

        // 遠くから近づくと決めた場合は、その場で溜め始めない
        if (GetDistanceBand(situation) == AttackDistanceBand.Far && !_attacksFromFar) return 0f;

        float distance = AllyBrainContext.HorizontalOffset(situation.Self.Position, situation.Boss.Position).magnitude;
        return Mathf.Clamp01((distance - situation.BossRadius) / skills.GetEffectiveReach(slot, 1f));
    }

    private static AttackDistanceBand GetDistanceBand(BattleSituation situation)
    {
        float distance = AllyBrainContext.HorizontalOffset(situation.Self.Position, situation.Boss.Position).magnitude;

        if (distance < NearDistance) return AttackDistanceBand.Near;
        return distance < MidDistance ? AttackDistanceBand.Mid : AttackDistanceBand.Far;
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
