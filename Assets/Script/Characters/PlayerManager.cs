using UnityEngine;

// 脚本名：PlayerManager (挂在场景独立的空物体上)
public class PlayerManager : MonoBehaviour
{
    public CharacterData_SO characterData_SO;
    public AttackData_SO attackData_SO;

    // 标准单例声明
    public static PlayerManager Instance { get; private set; }

    // 存储当前场景中真实存在的角色控制器引用
    [HideInInspector]
    public DualMovementController currentPlayer;

    private void Awake()
    {
        // 严格的单例初始化
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            Instance = this;
            // 可选：让Manager在切换场景时不被销毁
            // DontDestroyOnLoad(this.gameObject); 
        }

    }

    /// <summary>
    /// 供角色出生时调用的注册方法
    /// </summary>
    public void RegisterPlayer(DualMovementController player)
    {
        currentPlayer = player;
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