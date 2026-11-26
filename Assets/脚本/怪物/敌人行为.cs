using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 所有敌人的统一基类. 新敌人只需继承它并实现 受击/重置/应用定义.
/// 箭塔、子弹、刷怪器、模块生命都面向这个基类, 不再依赖 小怪.
/// </summary>
public abstract class 敌人行为 : MonoBehaviour
{
    public static readonly List<敌人行为> 全部 = new List<敌人行为>();
    public static int 总击杀 { get; private set; }

    public abstract float 血量 { get; }

    public abstract void 受击(float 伤害, Vector2 来源方向);

    public abstract void 应用定义(怪物定义 定义);

    public abstract void 重置(Vector3 位置, Transform 目标);

    public abstract void 设置血量倍率(float 倍率);

    public abstract GameObject 获取池模板();

    public abstract void 设置池模板(GameObject 模板);

    public static void 重置统计()
    {
        总击杀 = 0;
    }

    public static void 记录击杀()
    {
        总击杀++;
    }

    protected virtual void OnEnable()
    {
        if (!全部.Contains(this))
        {
            全部.Add(this);
        }
    }

    protected virtual void OnDisable()
    {
        全部.Remove(this);
    }
}
