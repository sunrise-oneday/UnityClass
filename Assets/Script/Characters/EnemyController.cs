using System;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState { GUARD, PATROL, CHASE, DEAD }

[RequireComponent(typeof(NavMeshAgent), typeof(AttackerController))]
public class EnemyController : MonoBehaviour
{
    public NavMeshAgent agent;
    public CharacterData_SO templateData;
    public CharacterData_SO enemyData;
    public AttackData_SO enemyAttackData;

    private CharacterStats stats;
    private AttackerController attackerController;
    private Animator animator;

    [SerializeField] private LayerMask attackWho;

    [Header("Animation")]
    private bool isWalk;
    private bool isRun;
    private bool isFollow;

    [Header("CharacterState")]
    public float sightRadius = 7f;
    public bool isGuard;
    private bool isDead;
    public float speed;
    private EnemyState enemystate;
    private GameObject attackTarget;

    [Header("PatrolState")]
    public float lookAtTime;
    private float remainingLookAtTime;
    public float patrolRange;
    private Vector3 wayPoint;
    private Vector3 guardPoint;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        attackerController = GetComponent<AttackerController>();
        speed = agent.speed;

        guardPoint = transform.position;
        wayPoint = transform.position;
        remainingLookAtTime = lookAtTime;
        if (templateData != null)
        {
            enemyData = Instantiate(templateData);
        }
    }

    void Start()
    {
        stats = GetComponent<CharacterStats>();
        if (stats == null)
        {
            stats = gameObject.AddComponent<CharacterStats>();
        }

        // 无论组件是否已存在，都用配置的数据初始化
        if (enemyData != null && enemyAttackData != null)
        {
            stats.Init(enemyData, enemyAttackData);
        }

        // 订阅死亡事件
        stats.OnDeath += OnEnemyDeath;

        if (attackerController != null)
        {
            attackerController.SetStats(stats);
            attackerController.attackData = enemyAttackData;
        }

        if (isGuard)
        {
            enemystate = EnemyState.GUARD;
        }
        else
        {
            enemystate = EnemyState.PATROL;
            GetNewWayPoint();
        }
    }

    private void OnDisable()
    {
        if (stats != null)
            stats.OnDeath -= OnEnemyDeath;
    }

    private void OnEnemyDeath()
    {
        isDead = true;
        animator.SetBool("isDead", true);
        enemystate = EnemyState.DEAD;
    }

    void Update()
    {
        if (attackerController != null)
            attackerController.TickCooldown(Time.deltaTime);

        SwitchState();
        SwitchAnimation();
    }

    private void SwitchState()
    {
        if (FoundPlayer())
        {
            enemystate = EnemyState.CHASE;
            EnemyChase();
        }
        else
        {
            enemystate = EnemyState.GUARD;
            EnemyPatrol();
        }

        if (isDead)
        {
            enemystate = EnemyState.DEAD;
        }

        switch (enemystate)
        {
            case EnemyState.DEAD:
                enabled = false;
                Destroy(gameObject);
                break;
        }
    }

    private void SwitchAnimation()
    {
        animator.SetBool("Walk", isWalk);
        animator.SetBool("Run", isRun);
        animator.SetBool("Follow", isFollow);
        animator.SetBool("isDead", isDead);
    }

    bool FoundPlayer()
    {
        var colliders = Physics.OverlapSphere(transform.position, sightRadius);
        foreach (var c in colliders)
        {
            if (c.CompareTag("Player"))
            {
                attackTarget = c.gameObject;
                return true;
            }
        }
        return false;
    }

    void EnemyChase()
    {
        isWalk = false;
        isRun = true;
        agent.speed = speed;

        if (!FoundPlayer())
        {
            isFollow = false;
            if (remainingLookAtTime > 0)
            {
                agent.destination = transform.position;
                remainingLookAtTime -= Time.deltaTime;
            }
            else if (isGuard)
            {
                enemystate = EnemyState.GUARD;
            }
            else
            {
                enemystate = EnemyState.PATROL;
            }
        }
        else
        {
            isFollow = true;
            agent.isStopped = false;
            agent.destination = attackTarget.transform.position;
        }

        if (attackTarget != null && attackerController != null)
        {
            if (attackerController.InAttackRange(attackTarget.transform.position) ||
                attackerController.InSkillRange(attackTarget.transform.position))
            {
                isFollow = false;
                agent.isStopped = true;

                if (attackerController.CanAttack())
                {
                    AttackAnimation();
                }
            }
        }
    }

    void EnemyPatrol()
    {
        isRun = false;
        agent.speed = speed * 0.5f;

        if (Vector3.Distance(wayPoint, transform.position) <= agent.stoppingDistance)
        {
            isWalk = false;
            if (remainingLookAtTime > 0)
            {
                remainingLookAtTime -= Time.deltaTime;
            }
            else
            {
                GetNewWayPoint();
            }
        }
        else
        {
            isWalk = true;
            agent.destination = wayPoint;
        }
    }

    void GetNewWayPoint()
    {
        remainingLookAtTime = lookAtTime;
        float randomPosX = UnityEngine.Random.Range(-patrolRange, patrolRange);
        float randomPosZ = UnityEngine.Random.Range(-patrolRange, patrolRange);
        Vector3 randomPos = new Vector3(guardPoint.x + randomPosX, guardPoint.y, guardPoint.z + randomPosZ);
        NavMeshHit hit;
        wayPoint = NavMesh.SamplePosition(randomPos, out hit, patrolRange, 1) ? hit.position : transform.position;
    }

    void AttackAnimation()
    {
        if (attackTarget == null) return;

        transform.LookAt(attackTarget.transform.position);

        if (attackerController.InAttackRange(attackTarget.transform.position))
        {
            animator.SetTrigger("TriggerAttack");
            attackerController.TryAttack();
        }
        else if (attackerController.InSkillRange(attackTarget.transform.position))
        {
            animator.SetTrigger("TriggerSkill");
            attackerController.TryAttack();
        }
    }

    public void Hitothers()
    {
        if (attackerController != null)
        {
            attackerController.OnAttackHit();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, sightRadius);
    }
}
