using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState { GUARD, PATROL, CHASE, DEAD }

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyController : MonoBehaviour
{
    public NavMeshAgent agent;
    public CharacterData_SO enemyData;
    public AttackData_SO enemyAttackData;
    private float lastAttackTime; //冷却时间


    [Header("Animation")]
    private Animator animator;
    private bool isWalk; //是否在行走
    private bool isRun; //是否在奔跑
    private bool isFollow;

    [Header("CharaterState")]
    public float sightRadius = 7f; //可视范围
    public bool isGuard;
    public float speed;
    private EnemyState enemystate;
    private GameObject AttackTarget;


    [Header("PatrolState")]
    public float lookAtTime; //
    private float remainingLookAtTime;  //停顿时间
    public float patrolRange;
    private Vector3 wayPoint;
    private Vector3 guardPoint;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        speed = agent.speed;

        guardPoint = transform.position;
        remainingLookAtTime = lookAtTime;
    }

    void Start()
    {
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

    // Update is called once per frame
    void Update()
    {
        SwitchState();
        SwitchAnimation();
        lastAttackTime -= Time.deltaTime;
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

        switch (enemystate)
        {
            case EnemyState.GUARD:
                break;
            case EnemyState.PATROL:
                break;
            case EnemyState.CHASE:
                break;
            case EnemyState.DEAD:
                break;
        }
    }

    private void SwitchAnimation()
    {
        animator.SetBool("Walk", isWalk);
        animator.SetBool("Run", isRun);
        animator.SetBool("Follow", isFollow);
        animator.SetBool("Critical", enemyAttackData.isCritical);
    }
    bool FoundPlayer()
    {
        var collider = Physics.OverlapSphere(transform.position, sightRadius);
        foreach (var tag in collider)
        {
            if (tag.CompareTag("Player"))
            {
                AttackTarget = tag.gameObject;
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
            {//停顿状态
                agent.destination = transform.position;
                remainingLookAtTime -= Time.deltaTime;
            }
            else if (isGuard)
            {//防守姿态
                enemystate = EnemyState.GUARD;
            }
            else
            {//巡逻姿态
                enemystate = EnemyState.PATROL;
            }
        }
        else
        {//追击状态
            isFollow = true;
            agent.isStopped = false;
            agent.destination = AttackTarget.transform.position;
        }
        if (TargetAttackRange() || TargetSkillRange())
        {
            isFollow = false;
            agent.isStopped = true;
            if (lastAttackTime <= 0)
            {
                lastAttackTime = enemyAttackData.coolDown;
                enemyAttackData.isCritical = UnityEngine.Random.value < enemyAttackData.criticalChance; //暴击判断
                AttackAnimation();
            }
        }
    }

    void EnemyPatrol()
    {
        isRun = false;
        agent.speed = speed * 0.5f;//巡逻速度减半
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

    }

    bool TargetAttackRange()
    {
        if (AttackTarget != null)
        {
            return Vector3.Distance(AttackTarget.transform.position, transform.position) <= enemyAttackData.attackRange;
        }
        return false;
    }
    bool TargetSkillRange()
    {
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, sightRadius);
    }
}
