/// <summary>
/// アイテムに触れたキャラへ与える効果。
/// PickupItem と同じ GameObject に、これを実装したコンポーネントを付けて使う
/// </summary>
public interface IPickupEffect
{
    /// <summary>
    /// 対象に効果を与える。
    /// 効果を与えられなかった場合（HP満タンで回復の意味がない等）は false を返し、アイテムは消費されない
    /// </summary>
    bool TryApply(MobContext target);
}
