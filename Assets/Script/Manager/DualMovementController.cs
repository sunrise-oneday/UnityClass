using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator), typeof(NavMeshAgent), typeof(PlayerAttackerController))]
public class DualMovementController : MonoBehaviour
{
    private Animator anim;
    private NavMeshAgent agent;
    private PlayerAttackerController attackerController;
    private CharacterStats stats;

    public CharacterData_SO characterData_SO;
    public AttackData_SO attackData_SO;

    public float keyboardMoveSpeed = 5.0f;
    public float rotationSpeed = 15f;

    public CharacterStats Stats => stats;
    public PlayerAttackerController Attacker => attackerController;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        attackerController = GetComponent<PlayerAttackerController>();
    }

    public void SetStats(CharacterStats cs)
    {
        stats = cs;
        if (attackerController != null)
        {
            attackerController.SetStats(stats);
            attackerController.attackData = attackData_SO;
        }
    }

    private void Start()
    {
        stats = GetComponent<CharacterStats>();
        if (stats != null)
        {
            if (attackerController != null)
            {
                attackerController.SetStats(stats);
                attackerController.attackData = attackData_SO;
            }
            return;
        }

        if (characterData_SO == null || attackData_SO == null)
        {
            Debug.LogWarning("DualMovementController: 请在 Inspector 中赋值 characterData_SO 和 attackData_SO", this);
            return;
        }

        stats = gameObject.AddComponent<CharacterStats>();
        stats.Init(characterData_SO, attackData_SO);

        if (attackerController != null)
        {
            attackerController.SetStats(stats);
            attackerController.attackData = attackData_SO;
        }
    }

    private void Update()
    {
        HandleMovementAndAnimation();

        if (stats != null && stats.CurrentHealth <= 0)
        {
            anim.SetBool("Isdead", true);
            enabled = false;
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

    public void MoveToPosition(Vector3 destination)
    {
        agent.SetDestination(destination);
    }

    public void InteractWithTarget(Transform target)
    {
        if (target != null)
        {
            StartCoroutine(TrackAndAttack(target));
        }
    }

    public void PlayAttack()
    {
        if (attackerController != null)
        {
            agent.ResetPath();
            attackerController.TryAttack();
        }
    }

    private IEnumerator TrackAndAttack(Transform target)
    {
        while (target != null)
        {
            float distance = Vector3.Distance(transform.position, target.position);

            if (stats != null && distance > stats.AttackRange)
            {
                agent.SetDestination(target.position);
            }
            else
            {
                agent.ResetPath();
                transform.LookAt(new Vector3(target.position.x, transform.position.y, target.position.z));

                if (attackerController != null && !attackerController.IsAttacking)
                {
                    attackerController.TryAttack();
                }
            }
            yield return null;
        }
    }
}