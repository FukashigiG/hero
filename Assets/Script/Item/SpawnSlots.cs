using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スポナーの生成位置ごとの占有状態と、同時に存在できるアイテム数の上限を管理する。
/// 数えるのはこのスポナーが生成したアイテムのみ
/// </summary>
public class SpawnSlots
{
    // アイテムが取られて Destroy されると Unity の null 判定で null になるので、それを空きとみなす
    private readonly PickupItem[] _items;
    private readonly int _maxActiveCount;

    // 空き位置を探すたびに new しないよう使い回す
    private readonly List<int> _freeIndexBuffer;

    /// <param name="slotCount">生成位置の数</param>
    /// <param name="maxActiveCount">同時に存在できるアイテム数。生成位置の数を超える場合は生成位置の数が上限になる</param>
    public SpawnSlots(int slotCount, int maxActiveCount)
    {
        _items = new PickupItem[slotCount];
        _maxActiveCount = Mathf.Min(maxActiveCount, slotCount);
        _freeIndexBuffer = new List<int>(slotCount);
    }

    /// <summary>
    /// 上限に達しておらず、新たに生成できるか
    /// </summary>
    public bool CanSpawn => CountActive() < _maxActiveCount;

    /// <summary>
    /// 空いている生成位置をランダムに1つ選ぶ。上限に達している場合は false を返す
    /// </summary>
    public bool TryPickFreeSlot(out int index)
    {
        index = -1;
        if (!CanSpawn) return false;

        CollectFreeIndices();
        if (_freeIndexBuffer.Count == 0) return false;

        index = _freeIndexBuffer[Random.Range(0, _freeIndexBuffer.Count)];
        return true;
    }

    /// <summary>
    /// 生成したアイテムを生成位置に結び付ける
    /// </summary>
    public void Register(int index, PickupItem item)
    {
        _items[index] = item;
    }

    private int CountActive()
    {
        int count = 0;
        for (int i = 0; i < _items.Length; i++)
        {
            if (_items[i] != null) count++;
        }
        return count;
    }

    private void CollectFreeIndices()
    {
        _freeIndexBuffer.Clear();
        for (int i = 0; i < _items.Length; i++)
        {
            if (_items[i] == null) _freeIndexBuffer.Add(i);
        }
    }
}
