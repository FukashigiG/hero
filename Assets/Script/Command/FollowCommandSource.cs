using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 操作キャラを追いかけるだけの入力元。
/// BT ができるまでの仮の AI（ResearchPlan.md 段階3で置き換える）
/// </summary>
public class FollowCommandSource : IMobCommandSource
{
    private readonly Transform _self;
    private readonly NavMeshAgent _agent;

    // 操作キャラは切り替わるため、参照を持たずに毎回取りに行く
    private readonly Func<Transform> _getLeader;

    private readonly float _followDistance;

    /// <param name="self">自分の Transform</param>
    /// <param name="agent">経路探索に使う NavMeshAgent</param>
    /// <param name="getLeader">追いかける相手（操作キャラ）を返す関数</param>
    /// <param name="followDistance">この距離以上離れたときだけ追いかける</param>
    public FollowCommandSource(Transform self, NavMeshAgent agent, Func<Transform> getLeader, float followDistance)
    {
        _self = self;
        _agent = agent;
        _getLeader = getLeader;
        _followDistance = followDistance;
    }

    public MobCommand ReadCommand()
    {
        Transform leader = _getLeader();
        if (leader == null) return default;

        _agent.SetDestination(leader.position);

        // 近くにいるときは止まり、くっつきすぎないようにする
        if ((leader.position - _self.position).magnitude < _followDistance) return default;

        Vector3 move = _agent.desiredVelocity;
        move.y = 0f;

        return new MobCommand(move.normalized, 0, 0);
    }
}
