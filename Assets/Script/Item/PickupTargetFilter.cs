using UnityEngine;

/// <summary>
/// アイテムに触れたコライダーが、アイテムを取れるキャラかどうかを判定する
/// </summary>
public static class PickupTargetFilter
{
    /// <summary>
    /// 生きているプレイヤー側のキャラであれば true を返し、target にそのキャラを入れる。
    /// 操作中かどうかは問わない（追従中の味方も取れる）
    /// </summary>
    public static bool TryGetTarget(Collider collider, out MobContext target)
    {
        target = null;

        if (!collider.TryGetComponent(out MobContext mob)) return false;
        if (!mob.isPlayerSide) return false;

        // 死亡したキャラの亡骸に触れて消費されるのを防ぐ
        if (!mob._status.isAlive) return false;

        target = mob;
        return true;
    }
}
