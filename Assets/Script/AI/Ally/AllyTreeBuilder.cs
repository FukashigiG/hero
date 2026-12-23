using AllyNode = BtNode<AllyBrainContext>;
using AllyCondition = ConditionNode<AllyBrainContext>;
using AllySelector = Selector<AllyBrainContext>;
using AllySequence = Sequence<AllyBrainContext>;

/// <summary>
/// 味方 AI の BT（「何をするか」）を組み立てる。木の形はここだけで読めるようにしておく。
/// 「いつ・どうやるか」は木に含めず Style に任せるため、BTのみ条件とハイブリッド条件で同じ木を使う
/// </summary>
public static class AllyTreeBuilder
{
    /// <summary>
    /// 木を組み立てて根を返す。
    /// 優先度：回避 ＞ 操作キャラの元へ戻る ＞ 攻撃 ＞ 追従 ＞ 待機
    /// </summary>
    /// <param name="followDistance">この距離より離れたら追いかけ、この距離まで近づいたら止まる</param>
    /// <param name="returnDistance">この距離より離れたら、攻撃より優先して操作キャラの元へ戻る</param>
    public static AllyNode Build(float followDistance, float returnDistance)
    {
        var returnCondition = new LeaderReturnCondition(returnDistance, followDistance);

        return new AllySelector("Root",
            new AllySequence("Evade",
                new AllyCondition("IsInDanger", AllyConditions.IsInDanger),
                new AllyCondition("HasReactedToDanger", AllyConditions.HasReactedToDanger),
                new EvadeNode("Evade")),

            new AllySequence("ReturnToLeader",
                new AllyCondition("IsFarFromLeader", returnCondition.ShouldReturn),
                new FollowLeaderNode("ReturnToLeader", followDistance)),

            new AllySequence("Attack",
                new AllyCondition("IsBossOpen", AllyConditions.IsBossOpen),
                new AllyCondition("CanAttack", AllyConditions.CanAttack),
                new AttackNode("Attack")),

            new AllySequence("Follow",
                new AllyCondition("IsAwayFromLeader", context => AllyConditions.IsFartherFromLeaderThan(context, followDistance)),
                new FollowLeaderNode("Follow", followDistance)),

            new IdleNode("Idle"));
    }
}
