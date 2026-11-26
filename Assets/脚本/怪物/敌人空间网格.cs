using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敌人空间网格: 每 0.15 秒重建一次, 供小怪做轻量分离, 避免关掉物理碰撞后叠在一起.
/// </summary>
public static class 敌人空间网格
{
    public const float 格子大小 = 1f;

    private static readonly Dictionary<Vector2Int, List<敌人行为>> 网格 = new Dictionary<Vector2Int, List<敌人行为>>();

    public static bool 已就绪 { get; private set; }

    public static void 重建(List<敌人行为> 全部)
    {
        foreach (List<敌人行为> 列表 in 网格.Values)
        {
            列表.Clear();
        }

        for (int i = 0; i < 全部.Count; i++)
        {
            敌人行为 敌人 = 全部[i];

            if (敌人 == null || !敌人.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector2Int 格子 = 坐标转格子(敌人.transform.position);

            if (!网格.TryGetValue(格子, out List<敌人行为> 列表))
            {
                列表 = new List<敌人行为>(8);
                网格[格子] = 列表;
            }

            列表.Add(敌人);
        }

        已就绪 = true;
    }

    public static void 收集附近(Vector3 位置, List<敌人行为> 结果)
    {
        结果.Clear();

        if (!已就绪)
        {
            return;
        }

        Vector2Int 中心 = 坐标转格子(位置);

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (网格.TryGetValue(new Vector2Int(中心.x + x, 中心.y + y), out List<敌人行为> 列表))
                {
                    结果.AddRange(列表);
                }
            }
        }
    }

    private static Vector2Int 坐标转格子(Vector3 位置)
    {
        return new Vector2Int(
            Mathf.FloorToInt(位置.x / 格子大小),
            Mathf.FloorToInt(位置.y / 格子大小));
    }
}
