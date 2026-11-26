using UnityEngine;

/// <summary>
/// 模块定义: 商店卡片、价格、升级费用和世界预制体都从这里读.
/// 以后新增模块类型只需要新建一个 Definition + 一个实现 模块行为 的预制体.
/// </summary>
[CreateAssetMenu(menuName = "游戏数据/模块定义", fileName = "模块定义")]
public class 模块定义 : ScriptableObject
{
    [Header("身份")]
    public string 编号 = "module";
    public string 显示名称 = "新模块";

    [TextArea(2, 4)]
    public string 描述;

    [Header("表现")]
    public Sprite 图标;
    public GameObject 预制体;

    [Header("经济")]
    public int 价格 = 100;
    public int 生命值 = 3;
    public int 最大等级 = 4;

    [Tooltip("相对核心的宽度比例; 1 = 与核心同宽, 0 使用默认 1")]
    public float 世界缩放 = 1f;
    public int[] 升级费用 = { 100, 200, 800 };

    public int 获取升级费用(int 当前等级)
    {
        int 索引 = Mathf.Clamp(当前等级 - 1, 0, 升级费用 != null ? 升级费用.Length - 1 : 0);

        if (升级费用 == null || 升级费用.Length == 0)
        {
            return 100;
        }

        return Mathf.Max(0, 升级费用[索引]);
    }
}
