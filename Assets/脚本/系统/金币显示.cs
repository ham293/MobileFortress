using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 金币 HUD: 在生命条下方显示金币图标 + 数字.
/// 挂在主角身上, 自动查找 金币系统 并创建 UI.
/// </summary>
public class 金币显示 : MonoBehaviour
{
    [Header("布局")]
    [SerializeField, Tooltip("距离屏幕右上角的边距")]
    private Vector2 边距 = new Vector2(24f, 24f);

    [SerializeField, Tooltip("金币行尺寸")]
    private Vector2 尺寸 = new Vector2(280f, 44f);

    [SerializeField, Tooltip("金币行距离生命条底部的间距")]
    private float 与生命条间距 = 8f;

    [Header("图标")]
    [SerializeField, Tooltip("金币图标; 留空则用脚本生成的圆点")]
    private Sprite 图标图;

    [Header("颜色")]
    [SerializeField, Tooltip("金币图标颜色")]
    private Color 金币颜色 = Color.white;

    private 金币系统 金币;
    private Text 数字;
    private Sprite 金币图标;
    private bool 使用生成图标;

    private void Start()
    {
        金币 = 金币系统.实例;

        if (金币 == null)
        {
            金币 = FindObjectOfType<金币系统>();
        }

        if (金币 == null)
        {
            return;
        }

        创建界面();
        金币.金币变化 += 刷新;
        刷新(金币.当前金币);
    }

    private void OnDestroy()
    {
        if (金币 != null)
        {
            金币.金币变化 -= 刷新;
        }

        if (使用生成图标 && 金币图标 != null && 金币图标.texture != null)
        {
            Destroy(金币图标.texture);
        }
    }

    private void 创建界面()
    {
        Font 字体 = 获取字体();

        GameObject 画布对象 = new GameObject("金币HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas 画布 = 画布对象.GetComponent<Canvas>();
        画布.renderMode = RenderMode.ScreenSpaceOverlay;
        画布.sortingOrder = 101;

        CanvasScaler 缩放 = 画布对象.GetComponent<CanvasScaler>();
        缩放.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        缩放.referenceResolution = new Vector2(1920f, 1080f);
        缩放.matchWidthOrHeight = 0.5f;

        GameObject 行对象 = new GameObject("金币行", typeof(RectTransform), typeof(Image));
        行对象.transform.SetParent(画布对象.transform, false);

        RectTransform 行矩形 = 行对象.GetComponent<RectTransform>();
        行矩形.anchorMin = new Vector2(1f, 1f);
        行矩形.anchorMax = new Vector2(1f, 1f);
        行矩形.pivot = new Vector2(1f, 1f);
        行矩形.sizeDelta = 尺寸;
        行矩形.anchoredPosition = new Vector2(-边距.x, -边距.y - 64f - 与生命条间距);

        Image 行背景 = 行对象.GetComponent<Image>();
        行背景.color = new Color(0f, 0f, 0f, 0.45f);
        行背景.raycastTarget = false;

        if (图标图 == null)
        {
            图标图 = Resources.Load<Sprite>("金币");
        }

        if (图标图 != null)
        {
            金币图标 = 图标图;
        }
        else
        {
            金币图标 = 创建金币图标();
            使用生成图标 = true;
        }

        GameObject 图标对象 = new GameObject("金币图标", typeof(RectTransform), typeof(Image));
        图标对象.transform.SetParent(行对象.transform, false);

        RectTransform 图标矩形 = 图标对象.GetComponent<RectTransform>();
        图标矩形.anchorMin = new Vector2(0f, 0.5f);
        图标矩形.anchorMax = new Vector2(0f, 0.5f);
        图标矩形.pivot = new Vector2(0f, 0.5f);
        图标矩形.anchoredPosition = new Vector2(10f, 0f);
        图标矩形.sizeDelta = new Vector2(28f, 28f);

        Image 图标 = 图标对象.GetComponent<Image>();
        图标.sprite = 金币图标;
        图标.color = 金币颜色;
        图标.preserveAspect = true;
        图标.raycastTarget = false;

        GameObject 数字对象 = new GameObject("金币数字", typeof(RectTransform), typeof(Text));
        数字对象.transform.SetParent(行对象.transform, false);

        RectTransform 数字矩形 = 数字对象.GetComponent<RectTransform>();
        数字矩形.anchorMin = new Vector2(0f, 0f);
        数字矩形.anchorMax = new Vector2(1f, 1f);
        数字矩形.offsetMin = new Vector2(48f, 0f);
        数字矩形.offsetMax = new Vector2(-10f, 0f);

        数字 = 数字对象.GetComponent<Text>();
        数字.font = 字体;
        数字.fontSize = 26;
        数字.alignment = TextAnchor.MiddleLeft;
        数字.color = Color.white;
        数字.raycastTarget = false;
        数字.text = "100";
    }

    private Sprite 创建金币图标()
    {
        const int 尺寸像素 = 32;

        Texture2D 纹理 = new Texture2D(尺寸像素, 尺寸像素, TextureFormat.RGBA32, false);
        纹理.filterMode = FilterMode.Point;

        Vector2 中心 = new Vector2(尺寸像素 * 0.5f - 0.5f, 尺寸像素 * 0.5f - 0.5f);
        float 半径 = 尺寸像素 * 0.42f;
        Color 亮金 = new Color(1f, 0.86f, 0.3f, 1f);
        Color 暗金 = new Color(0.85f, 0.6f, 0.1f, 1f);

        for (int y = 0; y < 尺寸像素; y++)
        {
            for (int x = 0; x < 尺寸像素; x++)
            {
                float 距离 = Vector2.Distance(new Vector2(x, y), 中心);

                if (距离 <= 半径)
                {
                    纹理.SetPixel(x, y, 距离 > 半径 - 4f ? 暗金 : 亮金);
                }
                else
                {
                    纹理.SetPixel(x, y, Color.clear);
                }
            }
        }

        纹理.Apply();
        return Sprite.Create(纹理, new Rect(0f, 0f, 尺寸像素, 尺寸像素), new Vector2(0.5f, 0.5f), 尺寸像素);
    }

    private void 刷新(int 当前金币)
    {
        if (数字 != null)
        {
            数字.text = 当前金币.ToString();
        }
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
}
