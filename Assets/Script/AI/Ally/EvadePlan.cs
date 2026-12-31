/// <summary>
/// 攻撃予告への避け方
/// </summary>
public enum EvadeMethod
{
    /// <summary>避けない（回避以外の行動を続ける）</summary>
    None,

    /// <summary>回避技で避ける。使えないときは走って逃げる</summary>
    Roll,

    /// <summary>回避技を使わず、歩いて範囲の外へ出る</summary>
    Walk
}

/// <summary>
/// 攻撃予告1つに対して、どう避けるか・いつ避け始めるか
/// </summary>
public readonly struct EvadePlan
{
    public EvadeMethod Method { get; }

    /// <summary>予告が出てから避け始めるまでの遅れ（秒）。Method が None のときは意味を持たない</summary>
    public float Delay { get; }

    public EvadePlan(EvadeMethod method, float delay)
    {
        Method = method;
        Delay = delay;
    }

    /// <summary>
    /// 予告が出てから elapsed 秒たった時点で、避け始めているべきか
    /// </summary>
    public bool HasStarted(float elapsed)
    {
        return Method != EvadeMethod.None && elapsed >= Delay;
    }
}
