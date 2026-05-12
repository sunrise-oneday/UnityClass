using System;
using UnityEngine;

/// <summary>
/// 敌人专用攻击控制器
/// - 普通攻击有冷却（coolDown）
/// - 技能有独立冷却（skillCoolDown）
/// - 需要每帧调用 TickCooldown
/// </summary>
public class AttackerController : MonoBehaviour
{
    [Header("References")]
    public CharacterStats stats;
    public AttackData_SO attackData;
    public Animator animator;

    [Header("Attack Settings")]
    public LayerMask targetLayer;

    private float attackCooldownTimer;
    private float skillCooldownTimer;

    // 受击动画触发器名称
    private const string HitTrigger = "TriggerGetHit";

    public bool IsCritical { get; private set; }

    private void OnDisable()
    {
        if (stats != null)
            stats.OnTakeDamage -= PlayHitAnimation;
    }

    public void SetStats(CharacterStats newStats)
    {
        // 取消旧订阅
        if (stats != null)
            stats.OnTakeDamage -= PlayHitAnimation;

        stats = newStats;

        // 订阅新事件
        if (stats != null)
            stats.OnTakeDamage += PlayHitAnimation;
    }

    private void PlayHitAnimation()
    {
        if (animator != null)
            animator.SetTrigger(HitTrigger);
    }

    public bool CanAttack()
    {
        if (stats == null || attackData == null) return false;
        if (stats.IsDead()) return false;
        return attackCooldownTimer <= 0f;
    }

    public bool CanUseSkill()
    {
        if (stats == null || attackData == null) return false;
        if (stats.IsDead()) return false;
        return skillCooldownTimer <= 0f;
    }

    /// <summary>
    /// 普通攻击（有冷却）
    /// </summary>
    public void TryAttack()
    {
        if (!CanAttack()) return;

        attackCooldownTimer = attackData.coolDown;
        animator.SetTrigger("TriggerAttack");
    }

    /// <summary>
    /// 技能攻击（有冷却）
    /// </summary>
    public void TrySkill()
    {
        if (!CanUseSkill()) return;

        skillCooldownTimer = attackData.skillCoolDown;
        animator.SetTrigger("TriggerSkill");
    }

    /// <summary>
    /// 冷却递减，需要在 EnemyController.Update() 中每帧调用
    /// </summary>
    public void TickCooldown(float deltaTime)
    {
        if (attackCooldownTimer > 0f)
            attackCooldownTimer -= deltaTime;
        if (skillCooldownTimer > 0f)
            skillCooldownTimer -= deltaTime;
    }

    /// <summary>
    /// 动画事件回调：造成伤害
    /// </summary>
    public void OnAttackHit()
    {
        if (stats == null || attackData == null) return;

        int damage = DamageCalculator.Calculate(attackData, out bool critical);
        IsCritical = critical;
        animator.SetBool("isCritical", critical);

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, stats.AttackRange, targetLayer);
        foreach (Collider collider in hitColliders)
        {
            if (collider.gameObject != gameObject)
            {
                IDamageable damageable = collider.GetComponent<IDamageable>();
                if (damageable != null && !damageable.IsDead())
                {
                    damageable.TakeDamage(damage);
                    return;
                }
            }
        }
    }

    /// <summary>
    /// 动画事件回调（兼容旧动画事件名称）
    /// </summary>
    public void Hitothers() => OnAttackHit();

    public bool InAttackRange(Vector3 target)
    {
        if (attackData == null) return false;
        return Vector3.Distance(transform.position, target) <= attackData.attackRange;
    }

    public bool InSkillRange(Vector3 target)
    {
        if (attackData == null) return false;
        return Vector3.Distance(transform.position, target) <= attackData.skillRange;
    }

    private void OnDrawGizmosSelected()
    {
        if (stats != null && stats.AttackRange > 0)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, stats.AttackRange);
        }
    }
}
