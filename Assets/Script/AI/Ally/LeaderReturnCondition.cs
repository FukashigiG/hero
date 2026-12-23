/// <summary>
/// 「操作キャラから大きく離れたので戻る」かどうかを判定する。
/// 戻り始める距離と戻り終える距離を分け、境目で攻撃と追従を行き来しないようにする
/// </summary>
public class LeaderReturnCondition
{
    private readonly float _startDistance;
    private readonly float _endDistance;

    private bool _isReturning;

    /// <param name="startDistance">これより離れたら戻り始める</param>
    /// <param name="endDistance">これ以下まで近づいたら戻り終える（startDistance より小さくする）</param>
    public LeaderReturnCondition(float startDistance, float endDistance)
    {
        _startDistance = startDistance;
        _endDistance = endDistance;
    }

    /// <summary>
    /// 戻るべきか。回避中など呼ばれないフレームがあっても、次に呼ばれたときの距離で判定し直す
    /// </summary>
    public bool ShouldReturn(AllyBrainContext context)
    {
        if (!context.TryGetLeaderDistance(out float distance))
        {
            _isReturning = false;
            return false;
        }

        if (_isReturning)
        {
            if (distance <= _endDistance) _isReturning = false;
        }
        else if (distance > _startDistance)
        {
            _isReturning = true;
        }

        return _isReturning;
    }
}
