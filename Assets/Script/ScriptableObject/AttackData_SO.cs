using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New AttackData", menuName = "Attack/AttackData")]
public class AttackData_SO : ScriptableObject
{
    public float attackRange;
    public float skillRange;
    public float coolDown;          // 攻击冷却（敌人使用）
    public float skillCoolDown;     // 技能冷却
    public int minDamage;
    public int maxDamage;
    public float criticalMutipler;  // 暴击加成
    public float criticalChance;    // 暴击概率
    public bool isCritical = false; // 保留字段，供未来使用
}
