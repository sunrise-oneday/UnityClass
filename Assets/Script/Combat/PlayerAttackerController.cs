using System;
using UnityEngine;

/// <summary>
/// 玩家专用攻击控制器
/// - 普通攻击无冷却，靠动画播放完毕限制
/// - 支持两段连击（Attack01 → Attack02）
/// - 技能有独立冷却
/// </summary>
public class PlayerAttackerController : MonoBehaviour
{
    [Header("References")]
    public CharacterStats stats;
    public AttackData_SO attackData;
    public Animator animator;

    [Header("Attack Settings")]
    public LayerMask targetLayer;
    public float comboTimeout = 0.5f;

    // 连击状态
    private bool isAttacking;
    private int currentComboIndex;
    private float comboTimer;
    private bool isComboRequested;
    private bool hasComboParameter;

    // 技能冷却
    private float skillCooldownTimer;

    // 受击动画触发器名称
    private const string HitTrigger = "TriggerGetHit";

    public bool IsAttacking => isAttacking;
    public bool IsCritical { get; private set; }

    public Transform shootPos;
    public GameObject atkEffect;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator != null)
        {
            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.name == "IsCombo" && param.type == AnimatorControllerParameterType.Bool)
                {
                    hasComboParameter = true;
                    break;
                }
            }
        }
    }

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

    private void Update()
    {
        // 技能冷却递减
        if (skillCooldownTimer > 0f)
            skillCooldownTimer -= Time.deltaTime;

        if (!isAttacking) return;

        // 连击计时器
        if (comboTimer > 0f)
            comboTimer -= Time.deltaTime;

        if (hasComboParameter)
            animator.SetBool("IsCombo", isComboRequested);

        // 检测动画状态
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // 第一段攻击结束
        if (currentComboIndex == 1 && stateInfo.IsName("Attack01") && stateInfo.normalizedTime >= 1f)
        {
            if (isComboRequested)
            {
                // 触发第二段连击
                currentComboIndex = 2;
                isComboRequested = false;
                comboTimer = comboTimeout;
                animator.SetTrigger("Trigger Atk");
            }
            if (isComboRequested && currentComboIndex == 2 && attackData.isCritical)
            {
                //触发第三段攻击
                currentComboIndex = 3;
                isComboRequested = false;
                comboTimer = comboTimeout;
            }
            else
            {
                ResetAttackState();
            }
        }
        // 第二段攻击结束
        else if (currentComboIndex == 2 && stateInfo.IsName("Attack02") && stateInfo.normalizedTime >= 1f)
        {
            ResetAttackState();
        }
        // 不在任何攻击状态，强制重置
        else if (!stateInfo.IsName("Attack01") && !stateInfo.IsName("Attack02"))
        {
            ResetAttackState();
        }
    }

    /// <summary>
    /// 普通攻击（无冷却，等动画播放完毕）
    /// </summary>
    public void TryAttack()
    {
        if (stats == null || stats.IsDead()) return;

        // 已在攻击中，记录连击请求，不生成新特效
        if (isAttacking)
        {
            if (currentComboIndex == 1)
            {
                isComboRequested = true;
                comboTimer = comboTimeout;
            }
            return;
        }

        // 开始新攻击，生成攻击特效
        GameObject atkeffObj = Instantiate(atkEffect, shootPos.position, shootPos.rotation);
        atkeffObj.transform.parent = shootPos.transform;

        currentComboIndex = 1;
        isComboRequested = false;
        comboTimer = comboTimeout;
        animator.SetTrigger("Trigger Atk");
        isAttacking = true;

    }

    /// <summary>
    /// 技能攻击（有冷却）
    /// </summary>
    public void TrySkill()
    {
        if (stats == null || attackData == null || stats.IsDead()) return;
        if (skillCooldownTimer > 0f) return;
        if (isAttacking) return;

        skillCooldownTimer = attackData.skillCoolDown;
        animator.SetTrigger("Trigger Def");
    }

    public bool CanUseSkill()
    {
        return stats != null && !stats.IsDead() && skillCooldownTimer <= 0f && !isAttacking;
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

    private void ResetAttackState()
    {
        currentComboIndex = 0;
        isAttacking = false;
        isComboRequested = false;
        comboTimer = 0f;
    }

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
