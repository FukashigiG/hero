using UnityEngine;

/// <summary>
/// 分位点（等間隔）で表した分布。実際のログの分布に従う値を抽選するために使う
/// </summary>
public class QuantileCurve
{
    private readonly float[] _values;

    /// <param name="values">最小値（P0）から最大値（P100）までを等間隔に並べた分位点。2つ以上</param>
    public QuantileCurve(float[] values)
    {
        _values = values;
    }

    /// <summary>
    /// 下から rate（0～1）の位置にある値を返す。一様乱数を渡すと、分布に従う値になる
    /// </summary>
    public float Evaluate(float rate)
    {
        float position = Mathf.Clamp01(rate) * (_values.Length - 1);
        int lower = Mathf.Min((int)position, _values.Length - 2);

        return Mathf.Lerp(_values[lower], _values[lower + 1], position - lower);
    }
}
