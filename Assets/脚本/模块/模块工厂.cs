using UnityEngine;

/// <summary>
/// 模块工厂: 唯一的“把 模块定义 变成世界模块”的入口.
/// 新模块只要有 模块定义 + 挂 模块行为 子类的预制体, 商店不需要再改分支.
/// </summary>
public static class 模块工厂
{
    public static 模块行为 创建(模块定义 定义, 商店系统 商店, 模块实例 模块, Transform 玩家,
        Vector2Int 坐标, float 玩家世界宽度)
    {
        if (定义 == null || 定义.预制体 == null || 模块 == null)
        {
            Debug.LogError("模块工厂: 模块定义或预制体为空。");
            return null;
        }

        GameObject 对象 = 玩家 != null
            ? Object.Instantiate(定义.预制体, 玩家, false)
            : Object.Instantiate(定义.预制体);

        模块行为 行为 = 对象.GetComponent<模块行为>();

        if (行为 == null)
        {
            Debug.LogError($"模块工厂: {定义.预制体.name} 没有挂 模块行为 子类。");
            Object.Destroy(对象);
            return null;
        }

        float 玩家世界缩放 = 玩家 != null ? Mathf.Abs(玩家.lossyScale.x) : 1f;

        if (玩家世界缩放 < 0.0001f)
        {
            玩家世界缩放 = 1f;
        }

        float 格内比例 = 定义.世界缩放 > 1f ? Mathf.Clamp(定义.世界缩放, 1f, 2f) : 1f;
        SpriteRenderer 核心渲染 = 玩家 != null ? 玩家.GetComponent<SpriteRenderer>() : null;

        if (核心渲染 == null && 玩家 != null)
        {
            核心渲染 = 玩家.GetComponentInChildren<SpriteRenderer>();
        }

        SpriteRenderer 渲染 = 对象.GetComponentInChildren<SpriteRenderer>();

        if (核心渲染 == null || 核心渲染.sprite == null || 渲染 == null || 渲染.sprite == null)
        {
            Debug.LogError("模块工厂: 核心或模块缺少 SpriteRenderer/Sprite, 无法按核心宽度缩放。");
        }

        float 核心图宽度 = 核心渲染 != null && 核心渲染.sprite != null ? 核心渲染.sprite.bounds.size.x : 1f;
        float 模块图宽度 = 渲染 != null && 渲染.sprite != null ? 渲染.sprite.bounds.size.x : 1f;
        float 核心本地缩放 = 玩家 != null ? Mathf.Abs(玩家.localScale.x) : 1f;
        float 模块本地缩放 = 核心本地缩放 * (核心图宽度 / Mathf.Max(0.0001f, 模块图宽度)) * 格内比例;

        if (模块本地缩放 < 0.0001f)
        {
            模块本地缩放 = 0.55f;
        }

        float 间距本地 = 核心图宽度 * 核心本地缩放;

        对象.transform.localPosition = new Vector3(坐标.x * 间距本地, 坐标.y * 间距本地, 0f);
        对象.transform.localScale = Vector3.one * 模块本地缩放;

        模块.世界对象 = 对象;
        模块.行为 = 行为;

        行为.应用定义(定义);
        行为.设置等级(模块.等级);

        模块生命 生命组件 = 对象.GetComponent<模块生命>();

        if (生命组件 == null)
        {
            生命组件 = 对象.AddComponent<模块生命>();
        }

        生命组件.初始化(商店, 模块, 定义.生命值 > 0 ? 定义.生命值 : 3);
        模块.模块生命 = 生命组件;

        if (对象.GetComponent<BoxCollider2D>() == null)
        {
            BoxCollider2D 碰撞 = 对象.AddComponent<BoxCollider2D>();
            碰撞.isTrigger = true;
            碰撞.size = Vector2.one;
        }

        return 行为;
    }
}
