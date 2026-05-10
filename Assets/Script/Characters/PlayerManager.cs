using UnityEngine;

// 脚本名：PlayerManager (挂在场景独立的空物体上)
public class PlayerManager : MonoBehaviour
{
    public CharacterData_SO characterData_SO;
    public AttackData_SO attackData_SO;
    public PlayerUIManager playerUIManager;

    // 标准单例声明
    public static PlayerManager Instance { get; private set; }

    // 存储当前场景中真实存在的角色控制器引用
    [HideInInspector]
    public DualMovementController currentPlayer;

    // 运行时角色属性（用于 UI 显示）
    private CharacterStats characterStats;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
        if (playerGO == null) return;

        DualMovementController dmc = playerGO.GetComponent<DualMovementController>();

        // 确保玩家身上有 CharacterStats 并正确初始化
        CharacterStats cs = playerGO.GetComponent<CharacterStats>();
        if (cs == null)
        {
            cs = playerGO.AddComponent<CharacterStats>();
        }
        
        // 无论组件是否已存在，都用 PlayerManager 的数据初始化
        if (characterData_SO != null && attackData_SO != null)
        {
            cs.Init(characterData_SO, attackData_SO);
        }

        characterStats = cs;
        if (dmc != null)
        {
            dmc.SetStats(cs);
            currentPlayer = dmc;
        }
    }

    void Update()
    {
        if (characterStats != null)
        {
            playerUIManager.UpdateHealthBar(characterStats.CurrentHealth, characterStats.MaxHealth);
            playerUIManager.UpdateStrengthBar(Instance.characterData_SO.currentStrength, Instance.characterData_SO.maxStrength);
        }
    }

    /// <summary>
    /// 供角色出生时调用的注册方法
    /// </summary>
    public void RegisterPlayer(DualMovementController player)
    {
        if (currentPlayer != null) return; // 已注册则跳过
        currentPlayer = player;
        if (characterStats == null)
            characterStats = player.Stats;
    }

    /// <summary>
    /// 供全局鼠标控制系统调用的统一寻路接口
    /// </summary>
    public void CommandPlayerMoveTo(Vector3 destination)
    {
        if (currentPlayer != null)
        {
            currentPlayer.MoveToPosition(destination);
        }
        else
        {
            Debug.LogWarning("指令下达失败：当前场景中没有存活的主角！");
        }
    }

    /// <summary>
    /// 供全局鼠标控制系统调用的统一交互接口
    /// </summary>
    public void CommandPlayerInteract(Transform target)
    {
        if (currentPlayer != null)
        {
            currentPlayer.InteractWithTarget(target);
        }
    }

    public void CommandPlayerAttack()
    {
        if (currentPlayer != null)
        {
            currentPlayer.PlayAttack();
        }
    }
}