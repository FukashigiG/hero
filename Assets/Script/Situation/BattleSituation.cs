using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// あるキャラから見た、ある時点の戦闘の状況。
/// 毎フレーム作り直さないよう、BattleSituationObserver が中身を上書きして使い回す。
/// 座標はワールド座標のまま持ち、相対位置などへの変換は使う側（ログ・BT）で行う
/// </summary>
public class BattleSituation
{
    private ActionSlotState[] _actionSlots = new ActionSlotState[0];
    private readonly List<MobState> _allies = new List<MobState>();
    private readonly List<WarningState> _warnings = new List<WarningState>();
    private readonly List<Vector3> _healItems = new List<Vector3>();

    /// <summary>観測した時刻（Time.time）</summary>
    public float Time { get; private set; }

    /// <summary>自分の状態</summary>
    public MobState Self { get; private set; }

    /// <summary>自分の体の半径。予告範囲に入っているかの判定（WarningArea.Contains）に使う</summary>
    public float SelfRadius { get; private set; }

    /// <summary>ノックバック中でなく、技を受け付けられる状態か</summary>
    public bool IsSelfActable { get; private set; }

    /// <summary>技の最中か</summary>
    public bool IsSelfActing { get; private set; }

    /// <summary>チャージ中か</summary>
    public bool IsSelfCharging { get; private set; }

    /// <summary>使用中（チャージ中を含む）の技のインデックス。無ければ -1</summary>
    public int SelfActionIndex { get; private set; }

    /// <summary>自分の各技の状態。インデックスは技のボタン（A/B/X/Y = 0～3）に対応する</summary>
    public IReadOnlyList<ActionSlotState> ActionSlots => _actionSlots;

    /// <summary>自分以外の味方（操作キャラを含む）</summary>
    public IReadOnlyList<MobState> Allies => _allies;

    /// <summary>ボスが出現しているか。false のとき Boss と BossActionId は意味を持たない</summary>
    public bool HasBoss { get; private set; }

    /// <summary>ボスの状態</summary>
    public MobState Boss { get; private set; }

    /// <summary>ボスの体の半径。技が届くか（中心からの距離で測る）の判定に使う</summary>
    public float BossRadius { get; private set; }

    /// <summary>ボスが使用中の技の ID（BossActionData.csv）。使っていなければ -1</summary>
    public int BossActionId { get; private set; } = -1;

    /// <summary>いま出ている攻撃予告</summary>
    public IReadOnlyList<WarningState> Warnings => _warnings;

    /// <summary>
    /// 自分の体が、いま出ている攻撃予告のどれかの範囲に重なっているか
    /// </summary>
    public bool IsSelfInAnyWarning()
    {
        return IsInAnyWarning(Self.Position);
    }

    /// <summary>
    /// 最も近い回復アイテムの位置を求める。1つも落ちていなければ false
    /// </summary>
    public bool TryGetNearestHealItem(out Vector3 position)
    {
        return TryFindNearestHealItem(float.PositiveInfinity, false, out position);
    }

    /// <summary>
    /// 取りに行っても攻撃予告に重ならない回復アイテムのうち、最も近いものの位置を求める。無ければ false
    /// </summary>
    /// <param name="maxDistance">この水平距離までのアイテムを対象にする</param>
    public bool TryGetNearestSafeHealItem(float maxDistance, out Vector3 position)
    {
        return TryFindNearestHealItem(maxDistance, true, out position);
    }

    private bool TryFindNearestHealItem(float maxDistance, bool excludesWarned, out Vector3 position)
    {
        position = default;
        bool isFound = false;
        float nearestDistance = maxDistance;

        for (int i = 0; i < _healItems.Count; i++)
        {
            Vector3 offset = _healItems[i] - Self.Position;
            offset.y = 0f;

            float distance = offset.magnitude;
            if (distance > nearestDistance) continue;
            if (excludesWarned && IsInAnyWarning(_healItems[i])) continue;

            position = _healItems[i];
            nearestDistance = distance;
            isFound = true;
        }

        return isFound;
    }

    // 自分の体がその位置にあるとき、いずれかの予告範囲に重なるか
    private bool IsInAnyWarning(Vector3 position)
    {
        // 毎フレーム呼ばれうるため、LINQ を使わずに回す
        for (int i = 0; i < _warnings.Count; i++)
        {
            if (_warnings[i].Area.Contains(position, SelfRadius)) return true;
        }

        return false;
    }

    internal void SetTime(float time)
    {
        Time = time;
    }

    internal void SetSelf(MobState self, float radius, bool isActable, bool isActing, bool isCharging, int actionIndex)
    {
        Self = self;
        SelfRadius = radius;
        IsSelfActable = isActable;
        IsSelfActing = isActing;
        IsSelfCharging = isCharging;
        SelfActionIndex = actionIndex;
    }

    internal void SetActionSlot(int index, ActionSlotState slot)
    {
        _actionSlots[index] = slot;
    }

    // 技の数はキャラごとに違い、初期化後は変わらないため、数が変わったときだけ作り直す
    internal void EnsureActionSlotCount(int count)
    {
        if (_actionSlots.Length != count) _actionSlots = new ActionSlotState[count];
    }

    internal void ClearAllies()
    {
        _allies.Clear();
    }

    internal void AddAlly(MobState ally)
    {
        _allies.Add(ally);
    }

    internal void SetBoss(MobState boss, float radius, int actionId)
    {
        HasBoss = true;
        Boss = boss;
        BossRadius = radius;
        BossActionId = actionId;
    }

    internal void ClearBoss()
    {
        HasBoss = false;
        Boss = default;
        BossRadius = 0f;
        BossActionId = -1;
    }

    internal void ClearWarnings()
    {
        _warnings.Clear();
    }

    internal void AddWarning(WarningState warning)
    {
        _warnings.Add(warning);
    }

    internal void ClearHealItems()
    {
        _healItems.Clear();
    }

    internal void AddHealItem(Vector3 position)
    {
        _healItems.Add(position);
    }
}

/// <summary>
/// キャラ1体の状態（自分・味方・ボス共通）
/// </summary>
public readonly struct MobState
{
    public Vector3 Position { get; }

    /// <summary>体の正面の向き</summary>
    public Vector3 Forward { get; }

    /// <summary>HP の割合（0～1）</summary>
    public float HpRate { get; }

    public bool IsAlive { get; }

    public MobState(Vector3 position, Vector3 forward, float hpRate, bool isAlive)
    {
        Position = position;
        Forward = forward;
        HpRate = hpRate;
        IsAlive = isAlive;
    }
}

/// <summary>
/// 技1つ分の使用可否にかかわる状態。
/// 使用タイプ（Normal / Charge / Press）でクールタイムの扱いが違うため、判定はせず生の値を持つ
/// </summary>
public readonly struct ActionSlotState
{
    /// <summary>技の ID（ActionData.csv）</summary>
    public int ActionId { get; }

    /// <summary>残りクールタイム（秒）</summary>
    public float RemainingCooltime { get; }

    /// <summary>コンボの受付中で、続けて使えるか</summary>
    public bool CanCombo { get; }

    public ActionSlotState(int actionId, float remainingCooltime, bool canCombo)
    {
        ActionId = actionId;
        RemainingCooltime = remainingCooltime;
        CanCombo = canCombo;
    }
}

/// <summary>
/// 出ている攻撃予告1つ分
/// </summary>
public readonly struct WarningState
{
    /// <summary>
    /// 予告の通し番号（観測しているキャラごとに 1 から振る）。
    /// ログで「どの予告に何秒で反応したか」を結び付けるために使う
    /// </summary>
    public int Id { get; }

    public WarningArea Area { get; }

    /// <summary>予告が出てからの経過時間（秒）</summary>
    public float Elapsed { get; }

    public WarningState(int id, WarningArea area, float elapsed)
    {
        Id = id;
        Area = area;
        Elapsed = elapsed;
    }
}
