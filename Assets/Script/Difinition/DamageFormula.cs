
using UnityEngine;

public static class DamageFormula
{
    // キャラの攻撃力と技の威力を元にした最終的な攻撃力を算出
    public static int Cal_AttackPoint(int attackerPower, int actionPower)
    {
        // 基礎値を算出
        int _base = (attackerPower + actionPower) / 2;

        // 乱数をかける
        int result = (int)(_base * UnityEngine.Random.Range(0.93f, 1.07f)) + UnityEngine.Random.Range(-1, 2);

        return Mathf.Clamp(result, 1, 9999);
    }

    public static int Cal_DefenceSubtraction(int attackP, int defenseP)
    {
        return attackP - (defenseP / 3);
    }
}
