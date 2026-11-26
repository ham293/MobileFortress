using UnityEngine;

/// <summary>爆炸光环: 圆形贴图快速放大并淡出, 给爆炸一个明确可见的范围提示.</summary>
public class 爆炸环 : MonoBehaviour
{
    [SerializeField] private float 持续时间 = 0.28f;

    private SpriteRenderer 渲染;
    private float 时间;
    private float 目标半径;

    public void 初始化(float 半径, Color 颜色)
    {
        目标半径 = Mathf.Max(0.2f, 半径);
        渲染 = GetComponent<SpriteRenderer>();

        if (渲染 != null)
        {
            渲染.color = 颜色;
        }

        transform.localScale = Vector3.one * 0.15f;
    }

    private void Update()
    {
        时间 += Time.deltaTime;
        float 进度 = Mathf.Clamp01(时间 / Mathf.Max(0.01f, 持续时间));
        float 大小 = Mathf.Lerp(0.15f, 目标半径 * 2f, 进度);
        transform.localScale = Vector3.one * 大小;

        if (渲染 != null)
        {
            Color 颜色 = 渲染.color;
            颜色.a = Mathf.Lerp(0.85f, 0f, 进度);
            渲染.color = 颜色;
        }

        if (进度 >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
