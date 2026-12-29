using UnityEngine;

/// <summary>
/// 最も近い回復アイテムへ NavMesh で移動する。向かえるアイテムが無ければ Failure。
/// アイテムは触れれば取れるため、取れたかどうかは前提条件（ConditionNode）に任せ、このノード自体は Running を返し続ける
/// </summary>
public class SeekHealItemNode : AllyActionNode
{
    private readonly float _searchDistance;

    /// <param name="name">ログやデバッグ表示で使う名前</param>
    /// <param name="searchDistance">この距離までのアイテムに向かう</param>
    public SeekHealItemNode(string name, float searchDistance) : base(name)
    {
        _searchDistance = searchDistance;
    }

    protected override NodeStatus TickAction(AllyBrainContext context)
    {
        // 他の味方に取られたら次のアイテムへ向かえるよう、目標を覚えずに毎回選び直す
        if (!context.Situation.TryGetNearestSafeHealItem(_searchDistance, out Vector3 itemPosition)) return NodeStatus.Failure;

        context.Agent.SetDestination(itemPosition);

        Vector3 move = context.Agent.desiredVelocity;
        move.y = 0f;

        context.SetMove(move.normalized);
        return NodeStatus.Running;
    }
}
