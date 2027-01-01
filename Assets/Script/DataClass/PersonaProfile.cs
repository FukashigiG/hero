using System.Collections.Generic;

/// <summary>
/// 癖の分布の種類。名前は PersonaTimingData.csv の Kind 列と一致させる
/// </summary>
public enum PersonaTimingKind
{
    /// <summary>予告が出てから回避技のボタンを押すまで（秒）。ボスの技ごとに違う</summary>
    EvadeRoll,

    /// <summary>予告が出てから歩いて避け始めるまで（秒）</summary>
    EvadeWalk,

    /// <summary>主力の攻撃（連続攻撃できる技）がすぐ使える状態になってから、攻撃するまで（秒）</summary>
    AttackHesitation,

    /// <summary>連続攻撃の続き（2段目以降）を出せる状態になってから、攻撃するまで（秒）。受付時間より長ければ、続きを出さない</summary>
    ComboHesitation,

    /// <summary>主力の攻撃がクールタイム中になってから、別の技で攻撃するまで（秒）。クールタイムより長ければ、明けるのを待つ</summary>
    CooldownHesitation,

    /// <summary>AttackHesitation の、ボスの技の最中に攻撃すると決めたときのもの（秒）</summary>
    AttackHesitationActing,

    /// <summary>ComboHesitation の、ボスの技の最中に攻撃すると決めたときのもの（秒）</summary>
    ComboHesitationActing,

    /// <summary>CooldownHesitation の、ボスの技の最中に攻撃すると決めたときのもの（秒）</summary>
    CooldownHesitationActing,

    /// <summary>チャージ技を溜める時間（秒）</summary>
    Charge,

    /// <summary>回復アイテムへ向かい始める HP の割合</summary>
    HealSeekHp,

    /// <summary>移動し続ける時間（秒）</summary>
    MoveRun,

    /// <summary>止まり続ける時間（秒）</summary>
    MoveStop,

    /// <summary>ボスが技を使っていない間の、ボスとの距離（m）</summary>
    KeepDistanceOpen,

    /// <summary>ボスが技を使っている間の、ボスとの距離（m）</summary>
    KeepDistanceActing
}

/// <summary>
/// 攻撃技を選ぶときのボスとの距離の区分。名前は PersonaAttackChoiceData.csv の DistanceBand 列と一致させる
/// </summary>
public enum AttackDistanceBand
{
    Near,
    Mid,
    Far
}

/// <summary>
/// ボスの技1つに対する動き方の割合。RollRate と WalkRate の残りは「避けない」
/// </summary>
public readonly struct PersonaBossActionRates
{
    /// <summary>回避技で避けようとする割合（0～1）。攻撃中などで技が出なかった場合も含む</summary>
    public float RollRate { get; }

    /// <summary>歩いて避ける割合（0～1）</summary>
    public float WalkRate { get; }

    /// <summary>その技の最中に攻撃する割合（0～1）</summary>
    public float AttackRate { get; }

    public PersonaBossActionRates(float rollRate, float walkRate, float attackRate)
    {
        RollRate = rollRate;
        WalkRate = walkRate;
        AttackRate = attackRate;
    }
}

/// <summary>
/// 参加者1人分の癖（プレイログから Analysis/build_model.py で計算したもの）
/// </summary>
public class PersonaProfile
{
    // PersonaTimingData.csv で、ボスの技によらない分布に付ける BossActionID
    private const int AnyBossAction = 0;

    private readonly Dictionary<int, PersonaBossActionRates> _bossActionRates = new Dictionary<int, PersonaBossActionRates>();
    private readonly Dictionary<(AttackDistanceBand, bool, bool, int), float> _attackShares =
        new Dictionary<(AttackDistanceBand, bool, bool, int), float>();
    private readonly Dictionary<(PersonaTimingKind, int), QuantileCurve> _timings =
        new Dictionary<(PersonaTimingKind, int), QuantileCurve>();

    public int Id { get; }

    /// <summary>参加者の匿名 ID</summary>
    public string Name { get; }

    /// <summary>自己申告の熟練度（1～5）</summary>
    public int SkillLevel { get; }

    /// <summary>ボスから遠く離れたとき（Far）に、近づく前にそこから攻撃する割合（0～1）</summary>
    public float FarAttackRate { get; }

    /// <summary>攻撃が届かない所にいて、ボスに隙があるとき、1秒あたりに攻めに行く回数</summary>
    public float EngagePerSecond { get; }

    /// <summary>連続攻撃の続き（2段目以降）を出せるときに攻撃するなら、別の技に変えずに続きを出す割合（0～1）</summary>
    public float ComboRate { get; }

    public PersonaProfile(int id, string name, int skillLevel, float farAttackRate, float engagePerSecond, float comboRate)
    {
        Id = id;
        Name = name;
        SkillLevel = skillLevel;
        FarAttackRate = farAttackRate;
        EngagePerSecond = engagePerSecond;
        ComboRate = comboRate;
    }

    /// <summary>
    /// ボスの技に対する動き方の割合。データに無い技なら false
    /// </summary>
    public bool TryGetBossActionRates(int bossActionId, out PersonaBossActionRates rates)
    {
        return _bossActionRates.TryGetValue(bossActionId, out rates);
    }

    /// <summary>
    /// その状況で出した攻撃のうち、技 actionId が占める割合（0～1）。データに無い技は 0
    /// </summary>
    /// <param name="isBossActing">ボスが技を使っているか</param>
    /// <param name="isMainReady">主力の攻撃（連続攻撃できる技）のクールタイムが明けているか</param>
    public float GetAttackShare(AttackDistanceBand band, bool isBossActing, bool isMainReady, int actionId)
    {
        return _attackShares.TryGetValue((band, isBossActing, isMainReady, actionId), out float share) ? share : 0f;
    }

    /// <summary>
    /// ボスの技によらない分布を取り出す。データに無ければ false
    /// </summary>
    public bool TryGetTiming(PersonaTimingKind kind, out QuantileCurve curve)
    {
        return TryGetTiming(kind, AnyBossAction, out curve);
    }

    /// <summary>
    /// ボスの技ごとの分布を取り出す。データに無ければ false
    /// </summary>
    public bool TryGetTiming(PersonaTimingKind kind, int bossActionId, out QuantileCurve curve)
    {
        return _timings.TryGetValue((kind, bossActionId), out curve);
    }

    internal void SetBossActionRates(int bossActionId, PersonaBossActionRates rates)
    {
        _bossActionRates[bossActionId] = rates;
    }

    internal void SetAttackShare(AttackDistanceBand band, bool isBossActing, bool isMainReady, int actionId, float share)
    {
        _attackShares[(band, isBossActing, isMainReady, actionId)] = share;
    }

    internal void SetTiming(PersonaTimingKind kind, int bossActionId, QuantileCurve curve)
    {
        _timings[(kind, bossActionId)] = curve;
    }
}
