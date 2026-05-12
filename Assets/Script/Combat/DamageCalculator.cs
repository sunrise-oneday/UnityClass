using UnityEngine;

public static class DamageCalculator
{
    public static int Calculate(AttackData_SO data, out bool isCritical)
    {
        if (data == null)
        {
            isCritical = false;
            return 0;
        }

        int baseDamage = Random.Range(data.minDamage, data.maxDamage + 1);
        isCritical = Random.value < data.criticalChance;


        if (isCritical)
        {
            return Mathf.RoundToInt(baseDamage * data.criticalMutipler);
        }
        return baseDamage;
    }
}
