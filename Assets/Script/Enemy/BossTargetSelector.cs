using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ボスが次に狙う相手を、生きている味方の中から選ぶ。
/// 基本は一番近い相手、一定の確率でそれ以外の相手を選ぶ
/// </summary>
public class BossTargetSelector
{
    private readonly IReadOnlyList<MobCtrler> _party;

    // 一番近い相手以外を狙う確率（0～1）
    private readonly float _otherTargetChance;

    // 技を選ぶたびに呼ばれるため、候補のリストは使い回す
    private readonly List<MobContext> _candidates = new List<MobContext>();

    /// <param name="party">狙う候補になる味方全員</param>
    /// <param name="otherTargetChance">一番近い相手以外を狙う確率（0～1）</param>
    public BossTargetSelector(IReadOnlyList<MobCtrler> party, float otherTargetChance)
    {
        _party = party;
        _otherTargetChance = otherTargetChance;
    }

    /// <summary>
    /// 狙う相手を選ぶ
    /// </summary>
    /// <param name="origin">ボスの位置</param>
    /// <returns>狙う相手。生きている味方がいなければ null</returns>
    public MobContext Select(Vector3 origin)
    {
        CollectCandidates();
        if (_candidates.Count == 0) return null;

        int nearest = FindNearestIndex(origin);

        // 近い相手だけを狙うと、離れて戦うキャラの回避のログが集まらないため、ときどき別の相手も狙う
        bool picksOther = _candidates.Count > 1 && Random.value < _otherTargetChance;

        return _candidates[picksOther ? PickIndexExcept(nearest) : nearest];
    }

    private void CollectCandidates()
    {
        _candidates.Clear();

        foreach (var member in _party)
        {
            // context は初期化に失敗したキャラでは null のまま
            if (member == null || member.context == null) continue;
            if (!member.context._status.isAlive) continue;

            _candidates.Add(member.context);
        }
    }

    private int FindNearestIndex(Vector3 origin)
    {
        int nearest = 0;
        float nearestSqrDistance = float.MaxValue;

        for (int i = 0; i < _candidates.Count; i++)
        {
            // 技の射程の判定と同じく、高さの差は無視する
            Vector3 toCandidate = _candidates[i].transform.position - origin;
            toCandidate.y = 0f;

            if (toCandidate.sqrMagnitude < nearestSqrDistance)
            {
                nearestSqrDistance = toCandidate.sqrMagnitude;
                nearest = i;
            }
        }

        return nearest;
    }

    // 除く番号以降を1つずらすことで、残りの候補から等確率で選ぶ
    private int PickIndexExcept(int excluded)
    {
        int index = Random.Range(0, _candidates.Count - 1);
        return index < excluded ? index : index + 1;
    }
}
