using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

[CreateAssetMenu(fileName = "New AttackData", menuName = "Attack/AttackData")]
public class AttackData_SO : ScriptableObject
{
    public float attackRange;
    public float skillRange;
    public float coolDown;
    public int minDamage;
    public int maxDamage;
    public bool isCritical = false;
    public float criticalMutipler;//暴击加成
    public float criticalChance;//暴击概率
}
