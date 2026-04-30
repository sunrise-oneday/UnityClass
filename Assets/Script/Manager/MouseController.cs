using UnityEngine;

public class MouseController : MonoBehaviour
{
    [Header("鼠标指针图标设置")]
    public Texture2D moveIcon;      // 移动图标（如箭头）
    public Texture2D attackIcon;    // 攻击图标（如剑）
    public Texture2D interactIcon;  // 交互图标（如齿轮或手）
    public Camera myCamera;

    // 鼠标指针的热点偏移量（通常设为图片中心点或左上角）
    public Vector2 hotspot = Vector2.zero;



    private void Update()
    {
        HandleMouseRaycast();
    }

    private void HandleMouseRaycast()
    {
        // 从摄像机向鼠标当前屏幕位置发射一条射线
        Ray ray = myCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            // ==========================================
            // 1. 悬停判断：根据射线打中的物体标签，改变鼠标图标
            // ==========================================
            switch (hit.collider.tag)
            {
                case "Ground":
                    Cursor.SetCursor(moveIcon, hotspot, CursorMode.Auto);
                    break;
                case "Enemy":

                    Cursor.SetCursor(attackIcon, hotspot, CursorMode.Auto);
                    break;
                case "NPC":
                case "Item":
                    Cursor.SetCursor(interactIcon, hotspot, CursorMode.Auto);
                    break;
                default:
                    // 没打中预设标签，恢复系统默认鼠标
                    Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                    break;
            }

            // ==========================================
            // 2. 点击判断：按下鼠标右键（或左键，依你游戏习惯）下达指令
            // ==========================================
            if (Input.GetMouseButtonDown(1)) // 1是右键，0是左键
            {
                if (hit.collider.CompareTag("Ground"))
                {
                    // 点击地面，通知单例让玩家移动
                    PlayerManager.Instance.CommandPlayerMoveTo(hit.point);
                }
                else if (hit.collider.CompareTag("Enemy") || hit.collider.CompareTag("NPC"))
                {
                    // 点击敌人或NPC，通知单例让玩家去执行交互/攻击
                    PlayerManager.Instance.CommandPlayerInteract(hit.transform);
                }
            }
        }
        else
        {
            // 射线打向了天空或屏幕外，恢复默认鼠标
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        if (Input.GetMouseButtonDown(0)) // 左键
        {
            if (hit.collider.CompareTag("Enemy") || hit.collider.CompareTag("NPC"))
            {
                PlayerManager.Instance.CommandPlayerInteract(hit.transform);
            }
            else
            {
                PlayerManager.Instance.CommandPlayerAttack();
            }
        }
    }
}