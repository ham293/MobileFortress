using UnityEngine;

/// <summary>
/// 模块_金矿: 按等级每秒产出金币 (20/40/80/160).
/// 生命/碰撞由 模块生命 负责.
/// </summary>
public class 模块金矿 : 模块行为
{
    [SerializeField, Tooltip("基础每秒金币")]
    private int 基础每秒金币 = 20;

    [SerializeField, Tooltip("等级 1~4, 每级产出翻倍")]
    private int 等级 = 1;

    private float 计时;

    public override int 当前等级 => 等级;
    public int 每秒金币 => 基础每秒金币 * (1 << (等级 - 1));

    public override void 设置等级(int 新等级)
    {
        等级 = Mathf.Clamp(新等级, 1, 4);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        计时 += Time.deltaTime;

        while (计时 >= 1f)
        {
            计时 -= 1f;

            if (金币系统.实例 != null)
            {
                金币系统.实例.添加(每秒金币);
            }
        }
    }
}
