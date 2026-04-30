using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("跟随目标")]
    public Transform target;

    [Header("平滑移动速度")]
    public float smoothSpeed = 10f;
    [Header("摄像机环绕速度 (I / K 键)")]
    [Tooltip("I键:顺时针环绕(从上方看)  K键:逆时针环绕")]
    public float orbitSpeed = 100f;

    // 摄像机与目标的固定距离/角度偏差
    private Vector3 offset;

    void Start()
    {
        if (target != null)
        {
            // 在游戏开始时，记录摄像机与目标的初始相对位置
            offset = transform.position - target.position;


        }
    }

    // 使用LateUpdate确保在角色(Update)移动完之后再移动相机，避免画面抖动
    void LateUpdate()
    {
        if (target == null) return;

        float yawInput = 0f;
        if (Input.GetKey(KeyCode.I))
        {
            yawInput += orbitSpeed * Time.deltaTime;
        }
        if (Input.GetKey(KeyCode.K))
        {
            yawInput -= orbitSpeed * Time.deltaTime;
        }
        if (Mathf.Abs(yawInput) > 0.01f)
        {
            offset = Quaternion.Euler(0f, yawInput, 0f) * offset;
        }



        // 计算相机的理想位置
        Vector3 desiredPosition = target.position + offset;

        // 平滑移动相机 (如果想要完全硬锁定跟随，可以直接写 transform.position = desiredPosition;)
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;
        transform.LookAt(target);//始终看向角色
    }
}