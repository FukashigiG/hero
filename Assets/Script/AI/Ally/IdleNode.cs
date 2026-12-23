using UnityEngine;

/// <summary>
/// 何もしない（その場に止まる）。他にやることが無いときの受け皿
/// </summary>
public class IdleNode : AllyActionNode
{
    public IdleNode(string name) : base(name)
    {
    }

    protected override NodeStatus TickAction(AllyBrainContext context)
    {
        context.SetMove(Vector3.zero);
        return NodeStatus.Success;
    }
}
