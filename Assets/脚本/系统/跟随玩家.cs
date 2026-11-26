using UnityEngine;

/// <summary>
/// 让物体每帧跟随目标的世界位置 (不改变旋转/缩放).
/// 用于模块塔容器, 保证装配好的塔像积木一样跟着主角走.
/// </summary>
public class 跟随玩家 : MonoBehaviour
{
    public Transform 目标;
    public Vector3 偏移 = Vector3.zero;

    private void LateUpdate()
    {
        if (目标 != null)
        {
            transform.position = 目标.position + 偏移;
        }
    }
}
