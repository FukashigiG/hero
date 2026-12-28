/// <summary>
/// 味方 AI の BT で使う前提条件。ConditionNode に渡して使う
/// </summary>
public static class AllyConditions
{
    /// <summary>
    /// 自分の体が攻撃予告の範囲に重なっているか
    /// </summary>
    public static bool IsInDanger(AllyBrainContext context)
    {
        return context.Situation.IsSelfInAnyWarning();
    }

    /// <summary>
    /// 重なっている予告のどれかについて、出てから反応の遅れ以上の時間がたったか
    /// </summary>
    public static bool HasReactedToDanger(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;
        var warnings = situation.Warnings;

        for (int i = 0; i < warnings.Count; i++)
        {
            WarningState warning = warnings[i];
            if (!warning.Area.Contains(situation.Self.Position, situation.SelfRadius)) continue;

            if (warning.Elapsed >= context.ReactionDelays.Get(situation, warning)) return true;
        }

        return false;
    }

    /// <summary>
    /// 回復アイテムを拾いに行くほど HP が減っているか
    /// </summary>
    public static bool IsHpLow(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        return situation.Self.HpRate <= context.Style.GetHealSeekHpRate(situation);
    }

    /// <summary>
    /// searchDistance 以内に、攻撃予告に重ならずに取れる回復アイテムがあるか。
    /// 予告範囲内のものを含めると、近づいては回避する動きを繰り返してしまう
    /// </summary>
    public static bool HasHealItem(AllyBrainContext context, float searchDistance)
    {
        return context.Situation.TryGetNearestSafeHealItem(searchDistance, out _);
    }

    /// <summary>
    /// ボスに隙があるか。ボスが技を使っておらず、攻撃予告も出ていないときを隙とする
    /// </summary>
    public static bool IsBossOpen(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        return situation.HasBoss
            && situation.Boss.IsAlive
            && situation.BossActionId < 0
            && situation.Warnings.Count == 0;
    }

    /// <summary>
    /// 攻撃に移れるか（使える攻撃技があるか、チャージを溜めている途中か）
    /// </summary>
    public static bool CanAttack(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        // チャージ中は溜めている技を撃ち切れるため、クールタイムに関係なく攻撃を続けられる
        if (situation.IsSelfCharging) return true;

        return context.Skills.HasReadyAttack(situation);
    }

    /// <summary>
    /// 操作キャラから distance より離れているか。操作キャラがいなければ false
    /// </summary>
    public static bool IsFartherFromLeaderThan(AllyBrainContext context, float distance)
    {
        return context.TryGetLeaderDistance(out float leaderDistance) && leaderDistance > distance;
    }
}
