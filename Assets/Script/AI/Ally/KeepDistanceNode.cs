/// <summary>
/// 攻撃しない間、ボスとの間合いを取る。どのくらい離れてどう動くかは Style に任せる。
/// 攻撃や回避に移るかどうかは前提条件（ConditionNode）が毎フレーム見るため、このノード自体は Running を返し続ける
/// </summary>
public class KeepDistanceNode : AllyActionNode
{
    public KeepDistanceNode(string name) : base(name)
    {
    }

    protected override NodeStatus TickAction(AllyBrainContext context)
    {
        context.SetMove(context.Style.GetKeepDistanceMove(context.Situation));
        return NodeStatus.Running;
    }
}
