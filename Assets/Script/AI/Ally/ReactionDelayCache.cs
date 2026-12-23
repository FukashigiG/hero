using System.Collections.Generic;

/// <summary>
/// 攻撃予告ごとの「回避を始めるまでの遅れ」を覚えておく。
/// 段階4で分布からサンプリングするようになったとき、毎フレーム引き直すと遅れの分布が崩れるため、予告1つにつき1回だけ決める
/// </summary>
public class ReactionDelayCache
{
    private readonly Dictionary<int, float> _delays = new Dictionary<int, float>();
    private readonly IAllyBehaviorStyle _style;

    /// <param name="style">遅れを決める先</param>
    public ReactionDelayCache(IAllyBehaviorStyle style)
    {
        _style = style;
    }

    /// <summary>
    /// 予告に対する遅れ（秒）を返す。初めて聞かれた予告なら、その場で Style に決めてもらう
    /// </summary>
    public float Get(BattleSituation situation, WarningState warning)
    {
        if (_delays.TryGetValue(warning.Id, out float delay)) return delay;

        delay = _style.GetEvadeReactionDelay(situation, warning);
        _delays.Add(warning.Id, delay);

        return delay;
    }

    /// <summary>
    /// 消えた予告の遅れを捨てる
    /// </summary>
    public void Forget(int warningId)
    {
        _delays.Remove(warningId);
    }

    /// <summary>
    /// すべて捨てる
    /// </summary>
    public void Clear()
    {
        _delays.Clear();
    }
}
