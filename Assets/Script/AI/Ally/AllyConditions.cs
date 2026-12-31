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
    /// 重なっている予告のどれかについて、避け始める時刻になったか
    /// </summary>
    public static bool HasReactedToDanger(AllyBrainContext context)
    {
        return TryGetReactedDanger(context, out _, out _);
    }

    /// <summary>
    /// 重なっている予告のうち、避け始める時刻になったものを1つ取り出す。無ければ false。
    /// 複数あるときは最初のものを返す（重なったときの最適な避け方までは求めない）
    /// </summary>
    /// <param name="danger">避ける予告</param>
    /// <param name="plan">その予告の避け方</param>
    public static bool TryGetReactedDanger(AllyBrainContext context, out WarningState danger, out EvadePlan plan)
    {
        BattleSituation situation = context.Situation;
        var warnings = situation.Warnings;

        for (int i = 0; i < warnings.Count; i++)
        {
            WarningState warning = warnings[i];
            if (!warning.Area.Contains(situation.Self.Position, situation.SelfRadius)) continue;

            EvadePlan warningPlan = context.EvadePlans.Get(situation, warning);
            if (!warningPlan.HasStarted(warning.Elapsed)) continue;

            danger = warning;
            plan = warningPlan;
            return true;
        }

        danger = default;
        plan = default;
        return false;
    }

    /// <summary>
    /// 重なっている予告のどれかを、これから避けるつもりか（まだ避け始めていないものも含む）
    /// </summary>
    public static bool IntendsToEvade(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;
        var warnings = situation.Warnings;

        for (int i = 0; i < warnings.Count; i++)
        {
            if (!warnings[i].Area.Contains(situation.Self.Position, situation.SelfRadius)) continue;
            if (context.EvadePlans.Get(situation, warnings[i]).Method != EvadeMethod.None) return true;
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
    /// 生きているボスがいて、いま攻撃してよいか。いつ攻めるかは比較条件ごとに変えるため Style に任せる
    /// </summary>
    public static bool IsAttackTiming(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        return situation.HasBoss
            && situation.Boss.IsAlive
            && context.Style.AllowsAttack(situation);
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
