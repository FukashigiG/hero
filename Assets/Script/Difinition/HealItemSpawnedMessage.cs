using UnityEngine;

/// <summary>
/// 回復アイテムがステージに出現したことの通知。
/// 取られると GameObject ごと破棄されるため、受け取った側は Item の null 判定で消えたことを知る
/// </summary>
public readonly struct HealItemSpawnedMessage
{
    /// <summary>出現したアイテム</summary>
    public Transform Item { get; }

    public HealItemSpawnedMessage(Transform item)
    {
        Item = item;
    }
}
