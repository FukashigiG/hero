using UnityEngine;

/// <summary>
/// 触れたキャラの HP を、最大HPに対する割合で回復する効果
/// </summary>
public class HealPickupEffect : MonoBehaviour, IPickupEffect
{
    [SerializeField, Range(0f, 1f)] private float _healRate = 0.3f;

    /// <summary>
    /// HP が満タンの場合は回復せず false を返す（アイテムを他のキャラのために残すため）
    /// </summary>
    public bool TryApply(MobContext target)
    {
        MobStatus status = target._status;
        if (status.HP.Value >= status.maxHP) return false;

        status.Heal(CalcHealPoint(status.maxHP));
        return true;
    }

    // 切り捨てると最大HPが小さいキャラで回復量が0になり得るので、切り上げる
    private int CalcHealPoint(int maxHP)
    {
        return Mathf.CeilToInt(maxHP * _healRate);
    }
}
