using System.Collections.Generic;

/// <summary>
/// ボスが次に使う技を、ターゲットとの距離と使用履歴から選ぶ
/// </summary>
public class BossActionSelector
{
    /// <summary>
    /// 使える技がないときに <see cref="Select"/> が返す値
    /// </summary>
    public const int NoAction = -1;

    private readonly IReadOnlyList<MobCtrler.ActionControl> _actions;

    // 技ごとの使用ペナルティ。射程と同じ単位（m）で、選出時に射程へ加算して比べる
    private readonly float[] _penalties;

    private readonly float _penaltyPerUse;
    private readonly float _penaltyRecoveryPerSecond;

    /// <param name="actions">ボスの所持技（MobCtrler.actions）</param>
    /// <param name="penaltyPerUse">1回使うごとに加算するペナルティ（m）</param>
    /// <param name="penaltyRecoveryPerSecond">1秒あたりに減るペナルティ（m）</param>
    public BossActionSelector(IReadOnlyList<MobCtrler.ActionControl> actions, float penaltyPerUse, float penaltyRecoveryPerSecond)
    {
        _actions = actions;
        _penalties = new float[actions.Count];
        _penaltyPerUse = penaltyPerUse;
        _penaltyRecoveryPerSecond = penaltyRecoveryPerSecond;
    }

    /// <summary>
    /// 時間経過でペナルティを減らす
    /// </summary>
    public void Tick(float deltaTime)
    {
        for (int i = 0; i < _penalties.Length; i++)
        {
            if (_penalties[i] <= 0f) continue;

            _penalties[i] -= _penaltyRecoveryPerSecond * deltaTime;
            if (_penalties[i] < 0f) _penalties[i] = 0f;
        }
    }

    /// <summary>
    /// 使う技のインデックスを選ぶ。
    /// 射程が距離以上の技のうち「射程 + ペナルティ」が最小のもの、
    /// 射程が届く技がなければ最も射程の長い技を選ぶ
    /// </summary>
    /// <param name="distance">ターゲットとの水平距離</param>
    /// <returns>actions のインデックス。すべてクールタイム中なら <see cref="NoAction"/></returns>
    public int Select(float distance)
    {
        int inRange = SelectInRange(distance);
        if (inRange != NoAction) return inRange;

        return SelectLongestReach();
    }

    /// <summary>
    /// 技を使ったことを記録し、連発されにくくする
    /// </summary>
    public void NotifyUsed(int index)
    {
        _penalties[index] += _penaltyPerUse;
    }

    private int SelectInRange(float distance)
    {
        int selected = NoAction;
        float bestScore = float.MaxValue;

        for (int i = 0; i < _actions.Count; i++)
        {
            if (!IsReady(i)) continue;

            float reach = _actions[i].actionData.Reach;
            if (reach < distance) continue;

            float score = reach + _penalties[i];
            if (score < bestScore)
            {
                bestScore = score;
                selected = i;
            }
        }

        return selected;
    }

    private int SelectLongestReach()
    {
        int selected = NoAction;
        float longestReach = float.MinValue;

        for (int i = 0; i < _actions.Count; i++)
        {
            if (!IsReady(i)) continue;

            float reach = _actions[i].actionData.Reach;
            if (reach > longestReach)
            {
                longestReach = reach;
                selected = i;
            }
        }

        return selected;
    }

    // MobCtrler.Action はクールタイム中の技を黙って無視するため、選出の段階で除外しておく
    private bool IsReady(int index)
    {
        return _actions[index].cooltime <= 0f;
    }
}
