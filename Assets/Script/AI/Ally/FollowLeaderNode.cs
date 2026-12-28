using UnityEngine;

/// <summary>
/// 操作キャラを NavMesh で追いかける。指定の距離まで近づけば Success、操作キャラがいなければ Failure
/// </summary>
public class FollowLeaderNode : AllyActionNode
{
    private readonly float _stopDistance;

    /// <param name="name">ログやデバッグ表示で使う名前</param>
    /// <param name="stopDistance">この距離まで近づいたら止まる（くっつきすぎないようにする）</param>
    public FollowLeaderNode(string name, float stopDistance) : base(name)
    {
        _stopDistance = stopDistance;
    }

    protected override NodeStatus TickAction(AllyBrainContext context)
    {
        if (!context.TryGetLeader(out Transform leader)) return NodeStatus.Failure;

        context.Agent.SetDestination(leader.position);

        float distance = AllyBrainContext.HorizontalOffset(context.Situation.Self.Position, leader.position).magnitude;
        if (distance <= _stopDistance)
        {
            context.SetMove(Vector3.zero);
            return NodeStatus.Success;
        }

        Vector3 move = context.Agent.desiredVelocity;
        move.y = 0f;

        context.SetMove(move.normalized);
        return NodeStatus.Running;
    }
}
