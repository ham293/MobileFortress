using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主角生命值 HUD: 屏幕右上角显示血条 + 数字 (HP 当前/最大).
/// 挂在主角身上, 自动查找 主角生命 组件并创建 UI.
/// </summary>
public class 主角生命显示 : MonoBehaviour
{
    [Header("布局")]
    [SerializeField, Tooltip("距离屏幕右上角的边距")]
    private Vector2 边距 = new Vector2(24f, 24f);

    [SerializeField, Tooltip("血条整体尺寸")]
    private Vector2 尺寸 = new Vector2(280f, 64f);

    [Header("颜色")]
    [SerializeField, Tooltip("血条填充颜色")]
    private Color 血条颜色 = new Color(0.9f, 0.2f, 0.2f, 1f);

    [SerializeField, Tooltip("背景颜色")]
    private Color 背景颜色 = new Color(0f, 0f, 0f, 0.55f);

    private 主角生命 生命;
    private Image 血条;
    private Text 数字;
    private Sprite 白色精灵;

    private void Start()
    {
        生命 = GetComponent<主角生命>();

        if (生命 == null)
        {
            生命 = FindObjectOfType<主角生命>();
        }

        if (生命 == null)
        {
            return;
        }

        创建界面();
        生命.生命值变化 += 刷新;
        刷新(生命.当前生命值, 生命.最大生命);
    }

    private void OnDestroy()
    {
        if (生命 != null)
        {
            生命.生命值变化 -= 刷新;
        }
    }

    private void 创建界面()
    {
        白色精灵 = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));

        GameObject 画布对象 = new GameObject("生命值HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas 画布 = 画布对象.GetComponent<Canvas>();
        画布.renderMode = RenderMode.ScreenSpaceOverlay;
        画布.sortingOrder = 100;

        CanvasScaler 缩放 = 画布对象.GetComponent<CanvasScaler>();
        缩放.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        缩放.referenceResolution = new Vector2(1920f, 1080f);
        缩放.matchWidthOrHeight = 0.5f;

        Vector2 右上 = new Vector2(1f, 1f);

        GameObject 背景对象 = new GameObject("背景", typeof(RectTransform), typeof(Image));
        背景对象.transform.SetParent(画布对象.transform, false);
        RectTransform 背景矩形 = 背景对象.GetComponent<RectTransform>();
        背景矩形.anchorMin = 右上;
        背景矩形.anchorMax = 右上;
        背景矩形.pivot = 右上;
        背景矩形.sizeDelta = 尺寸;
        背景矩形.anchoredPosition = new Vector2(-边距.x, -边距.y);

        Image 背景 = 背景对象.GetComponent<Image>();
        背景.sprite = 白色精灵;
        背景.color = 背景颜色;
        背景.raycastTarget = false;

        GameObject 血条对象 = new GameObject("血条", typeof(RectTransform), typeof(Image));
        血条对象.transform.SetParent(背景对象.transform, false);
        RectTransform 血条矩形 = 血条对象.GetComponent<RectTransform>();
        血条矩形.anchorMin = new Vector2(0f, 0f);
        血条矩形.anchorMax = new Vector2(1f, 1f);
        血条矩形.offsetMin = new Vector2(10f, 26f);
        血条矩形.offsetMax = new Vector2(-10f, -8f);

        血条 = 血条对象.GetComponent<Image>();
        血条.sprite = 白色精灵;
        血条.type = Image.Type.Filled;
        血条.fillMethod = Image.FillMethod.Horizontal;
        血条.fillOrigin = (int)Image.OriginHorizontal.Left;
        血条.color = 血条颜色;
        血条.raycastTarget = false;

        GameObject 数字对象 = new GameObject("数字", typeof(RectTransform), typeof(Text));
        数字对象.transform.SetParent(背景对象.transform, false);
        RectTransform 数字矩形 = 数字对象.GetComponent<RectTransform>();
        数字矩形.anchorMin = new Vector2(0f, 0f);
        数字矩形.anchorMax = new Vector2(1f, 0f);
        数字矩形.pivot = new Vector2(0.5f, 0f);
        数字矩形.offsetMin = new Vector2(10f, 2f);
        数字矩形.offsetMax = new Vector2(-10f, 24f);

        数字 = 数字对象.GetComponent<Text>();
        数字.font = 获取字体();
        数字.fontSize = 20;
        数字.alignment = TextAnchor.MiddleRight;
        数字.color = Color.white;
        数字.raycastTarget = false;
        数字.text = "生命 5 / 5";
    }

    private Font 获取字体()
    {
        Font 字体 = Resources.Load<Font>("中文字体");

        if (字体 != null)
        {
            return 字体;
        }

        try
        {
            字体 = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch
        {
            字体 = null;
        }

        if (字体 == null)
        {
            try
            {
                字体 = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            catch
            {
                字体 = null;
            }
        }

        return 字体;
    }

    private void 刷新(float 当前, float 最大)
    {
        if (血条 != null)
        {
            血条.fillAmount = 最大 > 0f ? Mathf.Clamp01(当前 / 最大) : 0f;
        }

        if (数字 != null)
        {
            数字.text = "生命 " + Mathf.CeilToInt(当前) + " / " + Mathf.CeilToInt(最大);
        }
    }
}
