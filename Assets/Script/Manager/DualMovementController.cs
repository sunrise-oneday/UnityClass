using System;
using UnityEngine;
using UnityEngine.AI;

// 脚本名：DualMovementController (挂在角色身上)
[RequireComponent(typeof(Animator), typeof(NavMeshAgent))]
public class DualMovementController : MonoBehaviour
{
    private Animator anim;
    private NavMeshAgent agent;

    private bool isAttacking = false;
    private int currentComboIndex = 0;
    private float comboTimer = 0f;
    public float comboTimeout = 0.5f;
    private bool IsCombo = false;
    private bool hasComboParameter = false;
    private float attackRange;

    public float keyboardMoveSpeed = 5.0f;
    public float rotationSpeed = 15f;

    [HideInInspector]
    public bool isCritical;//是否暴击

    private void Awake()
    {
        anim = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.name == "IsCombo" && param.type == AnimatorControllerParameterType.Bool)
            {
                hasComboParameter = true;
                break;
            }
        }
    }

    private void Start()
    {
        // 【关键接力】：角色出生时，主动把自己注册给全局单例管理器
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.RegisterPlayer(this);
        }
        if (PlayerManager.Instance != null && PlayerManager.Instance.attackData_SO != null)
        {
            attackRange = PlayerManager.Instance.attackData_SO.attackRange;
        }
        else
        {
            attackRange = 2.0f;
            Debug.LogWarning("Player的攻击范围未设置,使用默认的攻击范围");
        }
    }

    private void Update()
    {
        HandleMovementAndAnimation();
        CheckAttackAnimation();
        if (hasComboParameter)
        {
            anim.SetBool("IsCombo", IsCombo);
        }
    }

    private void HandleMovementAndAnimation()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 keyboardInput = new Vector3(h, 0, v).normalized;

        float currentSpeed = 0f;

        if (keyboardInput.magnitude > 0.1f)
        {
            if (agent.hasPath) agent.ResetPath();
            Vector3 moveDelta = keyboardInput * keyboardMoveSpeed * Time.deltaTime;
            agent.Move(moveDelta);

            if (moveDelta != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(keyboardInput);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
            }
            currentSpeed = keyboardMoveSpeed;
        }
        else
        {
            currentSpeed = agent.velocity.magnitude;
        }

        anim.SetFloat("speed", currentSpeed);
    }

    // 接收NavMesh移动指令的接口
    public void MoveToPosition(Vector3 destination)
    {
        agent.SetDestination(destination);
    }
    /// <summary>
    /// 供鼠标点击敌人/NPC时调用的追踪逻辑
    /// </summary>
    public void InteractWithTarget(Transform target)
    {
        // 核心逻辑：如果点的是敌人，应该先让 NavMeshAgent 寻路走到敌人身边，再执行攻击
        // 这里提供一个基础的追踪框架
        StartCoroutine(TrackAndAttack(target));
    }

    public void CheckAttackAnimation()
    {
        if (!isAttacking) return;

        if (comboTimer > 0f)
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f)
            {
                IsCombo = false;
            }
        }

        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);

        if (currentComboIndex == 1 && stateInfo.IsName("Attack01") && stateInfo.normalizedTime >= 1f)
        {
            if (IsCombo)
            {
                currentComboIndex = 2;
                IsCombo = false;
                comboTimer = comboTimeout;
                anim.SetTrigger("Trigger Atk");
            }
            else
            {
                ResetAttackState();
            }
        }
        else if (currentComboIndex == 2 && stateInfo.IsName("Attack02") && stateInfo.normalizedTime >= 1f)
        {
            ResetAttackState();
        }
        // 如果已经不在任何攻击状态（回到Idle或其他状态），强制重置
        else if (!stateInfo.IsName("Attack01") && !stateInfo.IsName("Attack02"))
        {
            ResetAttackState();
        }
    }

    private void ResetAttackState()
    {
        currentComboIndex = 0;
        isAttacking = false;
        IsCombo = false;
        comboTimer = 0f;
    }

    public void PlayAttack()
    {
        if (!isAttacking)
        {
            currentComboIndex = 1;
            IsCombo = false;
            comboTimer = comboTimeout;

            agent.ResetPath();
            anim.SetTrigger("Trigger Atk");
            isAttacking = true;
        }
        else if (currentComboIndex == 1)
        {
            IsCombo = true;
            comboTimer = comboTimeout;
        }
        else if (currentComboIndex == 2)
        {
        }
    }

    //攻击协程
    private System.Collections.IEnumerator TrackAndAttack(Transform target)
    {
        while (target != null)
        {
            float distance = Vector3.Distance(transform.position, target.position);

            if (distance > attackRange)
            {
                agent.SetDestination(target.position);
            }
            else
            {
                agent.ResetPath();
                transform.LookAt(new Vector3(target.position.x, transform.position.y, target.position.z));

                if (!isAttacking)
                {
                    PlayAttack();
                }

                yield return new WaitUntil(() => !isAttacking);

                yield break;
            }
            yield return null; //协程必带的语句
        }
    }
}