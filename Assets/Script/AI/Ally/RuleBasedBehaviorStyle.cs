using UnityEngine;

/// <summary>
/// 「いつ・どうやるか」を固定値と単純なルールで決める。
/// 段階4で学習モデルに置き換えたあとも、定量評価の「BTのみ」条件として使う
/// </summary>
public class RuleBasedBehaviorStyle : IAllyBehaviorStyle
{
    private readonly RuleBasedStyleSettings _settings;

    /// <param name="settings">反応の遅れなどの固定値</param>
    public RuleBasedBehaviorStyle(RuleBasedStyleSettings settings)
    {
        _settings = settings;
    }

    public string Name => "RuleBased";

    // 必ず回避技で、決まった遅れで避ける
    public EvadePlan PlanEvade(BattleSituation situation, WarningState warning)
    {
        return new EvadePlan(EvadeMethod.Roll, _settings.EvadeReactionDelay);
    }

    // ボスに隙があるとき（技を使っておらず、攻撃予告も出ていないとき）だけ攻撃する
    public bool AllowsAttack(BattleSituation situation, AllySkillSet skills)
    {
        return situation.BossActionId < 0 && situation.Warnings.Count == 0;
    }

    // 間合いを取らず、攻撃しない間は操作キャラを追いかける
    public bool KeepsDistance(BattleSituation situation)
    {
        return false;
    }

    public Vector3 GetKeepDistanceMove(BattleSituation situation, float maxDistance = float.PositiveInfinity)
    {
        return Vector3.zero;
    }

    // 使える技のうち威力が最も高いものを選ぶ。ゆらぎの無い「最適な選び方」にしておき、学習版との違いを見やすくする
    public int ChooseAttackSlot(BattleSituation situation, AllySkillSet skills)
    {
        int bestSlot = AllySkillSet.NoSlot;
        int bestPower = int.MinValue;

        var attackSlots = skills.AttackSlots;
        for (int i = 0; i < attackSlots.Count; i++)
        {
            int slot = attackSlots[i];
            if (!skills.IsReady(slot, situation)) continue;

            int power = skills.GetData(slot).Power;
            if (power <= bestPower) continue;

            bestSlot = slot;
            bestPower = power;
        }

        return bestSlot;
    }

    public float GetAttackHesitation(BattleSituation situation)
    {
        return _settings.AttackHesitation;
    }

    public float GetChargeDuration(BattleSituation situation, int slot)
    {
        return _settings.ChargeDuration;
    }

    public float GetHealSeekHpRate(BattleSituation situation)
    {
        return _settings.HealSeekHpRate;
    }

    // BT が決めた方向へそのまま動く（ゆらぎを入れない）
    public Vector3 ApplyMoveStyle(Vector3 desiredMove, BattleSituation situation)
    {
        return desiredMove;
    }
}
