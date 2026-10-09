using UnityEngine;

public static class DamageFormula
{
    public static int Cal_AttackPoint(int attackerPower, int actionPower)
    {
        return (attackerPower + actionPower) / 2;
    }

    public static int Cal_DefenceSubtraction(int attackP, int defenseP)
    {
        return attackP - (defenseP / 3);
    }
}
