using System.Collections.Generic;

/// <summary>
/// 攻撃予告ごとの避け方を覚えておく。
/// 避け方を分布からサンプリングする場合、毎フレーム引き直すと割合や遅れの分布が崩れるため、予告1つにつき1回だけ決める
/// </summary>
public class EvadePlanCache
{
    private readonly Dictionary<int, EvadePlan> _plans = new Dictionary<int, EvadePlan>();
    private readonly IAllyBehaviorStyle _style;

    /// <param name="style">避け方を決める先</param>
    public EvadePlanCache(IAllyBehaviorStyle style)
    {
        _style = style;
    }

    /// <summary>
    /// 予告に対する避け方を返す。初めて聞かれた予告なら、その場で Style に決めてもらう
    /// </summary>
    public EvadePlan Get(BattleSituation situation, WarningState warning)
    {
        if (_plans.TryGetValue(warning.Id, out EvadePlan plan)) return plan;

        plan = _style.PlanEvade(situation, warning);
        _plans.Add(warning.Id, plan);

        return plan;
    }

    /// <summary>
    /// 消えた予告の避け方を捨てる
    /// </summary>
    public void Forget(int warningId)
    {
        _plans.Remove(warningId);
    }

    /// <summary>
    /// すべて捨てる
    /// </summary>
    public void Clear()
    {
        _plans.Clear();
    }
}
