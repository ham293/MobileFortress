using UnityEngine;

/// <summary>
/// 所有可放置模块的行为基类.
/// 新模块只需要继承它并实现 当前等级 / 设置等级; 商店与升级逻辑会按基类处理.
/// </summary>
public abstract class 模块行为 : MonoBehaviour
{
    public 模块定义 定义 { get; protected set; }

    public abstract int 当前等级 { get; }

    public abstract void 设置等级(int 新等级);

    public virtual void 应用定义(模块定义 新定义)
    {
        定义 = 新定义;
    }
}
