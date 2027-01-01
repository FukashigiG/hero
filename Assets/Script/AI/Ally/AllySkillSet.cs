using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 味方1体が持つ技（A/B/X/Y）を、AI が判断に使う形でまとめたもの。
/// 技の構成は初期化後に変わらないため、最初に1回だけ作る
/// </summary>
public class AllySkillSet
{
    /// <summary>該当する技が無いことを表すインデックス</summary>
    public const int NoSlot = -1;

    private readonly ActionData[] _actions;
    private readonly List<int> _attackSlots = new List<int>();

    /// <summary>回避に使う技のインデックス。無ければ NoSlot</summary>
    public int EvadeSlot { get; } = NoSlot;

    /// <summary>主力の攻撃（連続攻撃できる技）のインデックス。無ければ NoSlot</summary>
    public int MainAttackSlot { get; } = NoSlot;

    /// <summary>攻撃に使う技のインデックス</summary>
    public IReadOnlyList<int> AttackSlots => _attackSlots;

    /// <param name="actions">キャラが持つ技（MobCtrler.actions）。インデックスはボタンに対応する</param>
    public AllySkillSet(IReadOnlyList<MobCtrler.ActionControl> actions)
    {
        _actions = new ActionData[actions.Count];

        for (int i = 0; i < actions.Count; i++)
        {
            ActionData data = actions[i].actionData;
            _actions[i] = data;

            switch (data.ActClassInfo.AiRole)
            {
                case ActionAiRole.Evade:
                    // 回避技が複数あっても、AI は最初の1つだけを使う
                    if (EvadeSlot == NoSlot) EvadeSlot = i;
                    break;

                case ActionAiRole.Attack:
                    _attackSlots.Add(i);
                    if (MainAttackSlot == NoSlot && data.ActClassInfo.Combo > 1) MainAttackSlot = i;
                    break;
            }
        }
    }

    /// <summary>
    /// 技のマスターデータ
    /// </summary>
    public ActionData GetData(int slot)
    {
        return _actions[slot];
    }

    /// <summary>
    /// いまボタンを押せば技が出る状態か（クールタイムが明けているか、コンボを続けられるか）
    /// </summary>
    public bool IsReady(int slot, BattleSituation situation)
    {
        if (slot < 0 || slot >= situation.ActionSlots.Count) return false;

        ActionSlotState state = situation.ActionSlots[slot];
        return state.RemainingCooltime <= 0f || state.CanCombo;
    }

    /// <summary>
    /// 使える攻撃技が1つでもあるか
    /// </summary>
    public bool HasReadyAttack(BattleSituation situation)
    {
        for (int i = 0; i < _attackSlots.Count; i++)
        {
            if (IsReady(_attackSlots[i], situation)) return true;
        }

        return false;
    }

    /// <summary>
    /// 技が届く距離（自分の中心から相手の体の表面まで）。
    /// チャージ技はチャージ量に応じて踏み込む距離が変わるため、チャージ時間から求める
    /// </summary>
    /// <param name="slot">技のインデックス</param>
    /// <param name="chargeDuration">チャージする時間（秒）。Charge 以外では使わない</param>
    public float GetEffectiveReach(int slot, float chargeDuration)
    {
        ActionData data = _actions[slot];
        if (data.ActClassInfo.UsageType != ActionUsageType.Charge) return data.Reach;

        // MobCtrler はチャージ秒数をそのままチャージ量にし、技側で 0～1 に丸めて距離に掛けている
        return data.Reach * Mathf.Clamp01(chargeDuration);
    }
}
