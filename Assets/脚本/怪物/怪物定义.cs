using UnityEngine;

/// <summary>
/// 怪物定义: 刷怪表按权重/解锁时间从这里选怪, 数值可覆盖预制体上的默认值.
/// 新怪物类型 = 一个新预制体 + 一个 Definition; 行为可继续用 小怪 或扩展.
/// </summary>
[CreateAssetMenu(menuName = "游戏数据/怪物定义", fileName = "怪物定义")]
public class 怪物定义 : ScriptableObject
{
    [Header("身份")]
    public string 编号 = "enemy";
    public string 显示名称 = "小怪";

    [Header("表现")]
    public GameObject 预制体;
    public Sprite 图标;
    public Color 颜色 = Color.white;
    public Vector3 缩放 = Vector3.one;

    [Header("数值覆盖 (0 = 不覆盖)")]
    public float 最大血量 = 0f;
    public float 移动速度 = 0f;
    public float 攻击距离 = 0f;
    public float 冲撞速度 = 0f;
    public int 金币奖励 = -1;

    [Header("刷怪表")]
    [Tooltip("相对权重, 越大越常出")]
    public float 权重 = 1f;

    [Tooltip("游戏进行多少秒后加入刷怪表")]
    public float 解锁时间 = 0f;
}
