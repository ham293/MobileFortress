#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 刷怪难度曲线编辑器: 右键空白加点、左键拖动点、右键点删除; 横轴最大时间可调.
/// 菜单: 工具/刷怪难度曲线
/// </summary>
public class 难度曲线调节器 : EditorWindow
{
    private 刷怪器 目标;
    private SerializedObject 序列对象;

    private SerializedProperty 曲线属性;
    private SerializedProperty 曲线最大时间;
    private SerializedProperty 最大每秒;
    private SerializedProperty 单帧最多生成;
    private SerializedProperty 数量上限;

    private int 拖动点 = -1;
    private bool 正在拖动;
    private int 选中点 = -1;
    private int 拖动手柄;
    private bool 正在拖手柄;

    private static readonly Color 曲线颜色 = new Color(0.25f, 0.85f, 1f, 1f);
    private static readonly Color 点颜色 = new Color(1f, 0.82f, 0.25f, 1f);
    private static readonly Color 选中点颜色 = new Color(1f, 0.35f, 0.25f, 1f);
    private static readonly Color 左手柄颜色 = new Color(0.3f, 0.95f, 0.55f, 1f);
    private static readonly Color 右手柄颜色 = new Color(0.35f, 0.65f, 1f, 1f);

    [MenuItem("工具/刷怪难度曲线")]
    public static void 打开()
    {
        难度曲线调节器 窗口 = GetWindow<难度曲线调节器>("刷怪难度曲线");
        窗口.minSize = new Vector2(720f, 760f);
        窗口.Show();
    }

    private void OnEnable()
    {
        查找目标();
    }

    private void OnFocus()
    {
        if (目标 == null)
        {
            查找目标();
        }
    }

    private void 查找目标()
    {
        目标 = FindObjectOfType<刷怪器>();

        if (目标 == null)
        {
            刷怪器[] 全部 = FindObjectsOfType<刷怪器>(true);

            if (全部.Length > 0)
            {
                目标 = 全部[0];
            }
        }

        绑定();
    }

    private void 绑定()
    {
        if (目标 == null)
        {
            序列对象 = null;
            曲线属性 = null;
            return;
        }

        序列对象 = new SerializedObject(目标);
        曲线属性 = 序列对象.FindProperty("难度曲线");
        曲线最大时间 = 序列对象.FindProperty("曲线最大时间");
        最大每秒 = 序列对象.FindProperty("最大每秒");
        单帧最多生成 = 序列对象.FindProperty("单帧最多生成");
        数量上限 = 序列对象.FindProperty("数量上限");
    }

    private static AnimationCurve 默认曲线()
    {
        AnimationCurve 曲线 = new AnimationCurve(
            new Keyframe(0f, 2f),
            new Keyframe(60f, 3f),
            new Keyframe(300f, 27f),
            new Keyframe(600f, 102f),
            new Keyframe(601f, 306f),
            new Keyframe(1200f, 1000f));
        曲线.preWrapMode = WrapMode.Clamp;
        曲线.postWrapMode = WrapMode.Clamp;
        return 曲线;
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("刷怪难度曲线", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("左键拖动点位改位置；选中点后拖动绿色/蓝色手柄改左右斜率；右键空白处加点；右键点位删除。",
            MessageType.Info);

        刷怪器 新目标 = (刷怪器)EditorGUILayout.ObjectField("刷怪器", 目标, typeof(刷怪器), true);

        if (新目标 != 目标)
        {
            目标 = 新目标;
            绑定();
        }

        if (目标 == null || 序列对象 == null)
        {
            EditorGUILayout.Space(10f);
            EditorGUILayout.HelpBox("场景里没有找到刷怪器。", MessageType.Warning);

            if (GUILayout.Button("查找场景中的刷怪器", GUILayout.Height(30f)))
            {
                查找目标();
            }

            return;
        }

        序列对象.Update();

        if (曲线属性 == null || 曲线最大时间 == null || 最大每秒 == null
            || 单帧最多生成 == null || 数量上限 == null)
        {
            EditorGUILayout.HelpBox("刷怪器字段不完整，请确认没有改过字段名。", MessageType.Error);
            return;
        }

        AnimationCurve 曲线 = 曲线属性.animationCurveValue;

        if (曲线 == null)
        {
            曲线 = 默认曲线();
            曲线属性.animationCurveValue = 曲线;
            序列对象.ApplyModifiedProperties();
        }

        绘制曲线图(曲线);
        EditorGUILayout.Space(8f);
        绘制参数();
        EditorGUILayout.Space(8f);
        绘制按钮();

        if (GUI.changed)
        {
            序列对象.ApplyModifiedProperties();
            EditorUtility.SetDirty(目标);
            SceneView.RepaintAll();
        }
    }

    private float 曲线值(AnimationCurve 曲线, float 时间)
    {
        float 限时 = Mathf.Max(60f, 曲线最大时间.floatValue);
        float t = Mathf.Clamp(时间, 0f, 限时);
        return Mathf.Min(最大每秒.floatValue, Mathf.Max(0f, 曲线.Evaluate(t)));
    }

    private void 绘制曲线图(AnimationCurve 曲线)
    {
        Rect 外框 = GUILayoutUtility.GetRect(10f, 330f, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(外框, new Color(0.11f, 0.12f, 0.15f, 1f));

        Rect 绘图区 = new Rect(外框.x + 60f, 外框.y + 18f, 外框.width - 80f, 外框.height - 56f);

        float 时长 = Mathf.Max(60f, 曲线最大时间.floatValue);
        float 纵轴最大 = Mathf.Max(10f, 最大每秒.floatValue);

        for (int i = 0; i <= 120; i++)
        {
            纵轴最大 = Mathf.Max(纵轴最大, 曲线值(曲线, 时长 * i / 120f));
        }

        纵轴最大 = Mathf.Ceil(纵轴最大 / 10f) * 10f;

        Handles.BeginGUI();

        for (int i = 0; i <= 4; i++)
        {
            float y = 绘图区.y + 绘图区.height * i / 4f;
            Handles.color = new Color(1f, 1f, 1f, 0.09f);
            Handles.DrawLine(new Vector3(绘图区.x, y), new Vector3(绘图区.xMax, y));
        }

        for (int i = 0; i <= 4; i++)
        {
            float x = 绘图区.x + 绘图区.width * i / 4f;
            Handles.color = new Color(1f, 1f, 1f, 0.09f);
            Handles.DrawLine(new Vector3(x, 绘图区.y), new Vector3(x, 绘图区.yMax));
        }

        Handles.color = new Color(1f, 1f, 1f, 0.35f);
        Handles.DrawLine(new Vector3(绘图区.x, 绘图区.yMax), new Vector3(绘图区.xMax, 绘图区.yMax));
        Handles.DrawLine(new Vector3(绘图区.x, 绘图区.y), new Vector3(绘图区.x, 绘图区.yMax));

        Vector3[] 点 = new Vector3[241];

        for (int i = 0; i < 点.Length; i++)
        {
            float t = 时长 * i / (点.Length - 1);
            float 每秒 = 曲线值(曲线, t);
            float x = 绘图区.x + 绘图区.width * t / 时长;
            float y = 绘图区.yMax - 绘图区.height * 每秒 / 纵轴最大;
            点[i] = new Vector3(x, y, 0f);
        }

        Handles.color = 曲线颜色;
        Handles.DrawAAPolyLine(3f, 点);

        Keyframe[] 键 = 曲线.keys;

        for (int i = 0; i < 键.Length; i++)
        {
            Vector2 屏幕点 = 时间值转屏幕(键[i].time, 键[i].value, 绘图区, 时长, 纵轴最大);
            bool 选中 = i == 拖动点 || i == 选中点;

            Handles.color = 选中 ? 选中点颜色 : 点颜色;
            Handles.DrawSolidDisc(new Vector3(屏幕点.x, 屏幕点.y, 0f), Vector3.forward, 选中 ? 7f : 5.5f);
            Handles.color = new Color(0.05f, 0.05f, 0.05f, 1f);
            Handles.DrawWireDisc(new Vector3(屏幕点.x, 屏幕点.y, 0f), Vector3.forward, 选中 ? 7f : 5.5f);
        }

        if (选中点 >= 0 && 选中点 < 键.Length)
        {
            Keyframe 选中键 = 键[选中点];
            Vector2 中心 = 时间值转屏幕(选中键.time, 选中键.value, 绘图区, 时长, 纵轴最大);

            float 左时间 = 手柄时间(键, 选中点, true, 时长);
            float 右时间 = 手柄时间(键, 选中点, false, 时长);
            float 左值 = 选中键.value + 选中键.inTangent * (左时间 - 选中键.time);
            float 右值 = 选中键.value + 选中键.outTangent * (右时间 - 选中键.time);

            Vector2 左手柄 = 时间值转屏幕(左时间, 左值, 绘图区, 时长, 纵轴最大);
            Vector2 右手柄 = 时间值转屏幕(右时间, 右值, 绘图区, 时长, 纵轴最大);

            Handles.color = 左手柄颜色;
            Handles.DrawLine(中心, 左手柄);
            Handles.DrawSolidDisc(左手柄, Vector3.forward, 5f);

            Handles.color = 右手柄颜色;
            Handles.DrawLine(中心, 右手柄);
            Handles.DrawSolidDisc(右手柄, Vector3.forward, 5f);
        }

        Handles.EndGUI();

        GUIStyle 小字 = new GUIStyle(EditorStyles.miniLabel);
        小字.normal.textColor = new Color(0.75f, 0.78f, 0.85f, 1f);

        for (int i = 0; i <= 4; i++)
        {
            float t = 时长 * i / 4f;
            float x = 绘图区.x + 绘图区.width * i / 4f;
            string 标签 = t >= 60f ? (t / 60f).ToString("0.#") + "min" : t.ToString("0") + "s";
            GUI.Label(new Rect(x - 30f, 外框.yMax - 22f, 60f, 18f), 标签, 小字);
        }

        for (int i = 0; i <= 4; i++)
        {
            float 值 = 纵轴最大 * i / 4f;
            float y = 绘图区.yMax - 绘图区.height * i / 4f;
            GUI.Label(new Rect(外框.x + 2f, y - 9f, 54f, 18f), 值.ToString("0") + "/s", 小字);
        }

        string 摘要 = "0 " + 曲线值(曲线, 0f).ToString("0") + "/s"
            + "   |   " + (时长 / 2f / 60f).ToString("0.#") + "min " + 曲线值(曲线, 时长 / 2f).ToString("0") + "/s"
            + "   |   " + (时长 / 60f).ToString("0.#") + "min " + 曲线值(曲线, 时长).ToString("0") + "/s";
        EditorGUILayout.LabelField(摘要, 小字);

        处理鼠标(曲线, 外框, 绘图区, 时长, 纵轴最大);
    }

    private Vector2 时间值转屏幕(float 时间, float 值, Rect 绘图区, float 时长, float 纵轴最大)
    {
        float x = 绘图区.x + 绘图区.width * Mathf.Clamp01(时间 / 时长);
        float y = 绘图区.yMax - 绘图区.height * Mathf.Clamp01(值 / 纵轴最大);
        return new Vector2(x, y);
    }

    private void 处理鼠标(AnimationCurve 曲线, Rect 外框, Rect 绘图区, float 时长, float 纵轴最大)
    {
        Event 事件 = Event.current;
        Vector2 鼠标 = 事件.mousePosition;

        if (事件.type == EventType.MouseUp && (正在拖动 || 正在拖手柄))
        {
            正在拖动 = false;
            正在拖手柄 = false;
            拖动点 = -1;
            拖动手柄 = 0;
            事件.Use();
            Repaint();
            return;
        }

        if (!绘图区.Contains(鼠标) && !外框.Contains(鼠标))
        {
            return;
        }

        float 时间 = Mathf.Clamp((鼠标.x - 绘图区.x) / 绘图区.width * 时长, 0f, 时长);
        float 值 = Mathf.Clamp((绘图区.yMax - 鼠标.y) / 绘图区.height * 纵轴最大, 0f, 纵轴最大);

        if (事件.type == EventType.MouseDown && 事件.button == 1)
        {
            int 最近 = 找最近点(曲线, 鼠标, 绘图区, 时长, 纵轴最大);

            Undo.RecordObject(目标, "编辑难度曲线");

            if (最近 >= 0)
            {
                if (曲线.length > 2)
                {
                    List<Keyframe> 列表 = new List<Keyframe>(曲线.keys);
                    列表.RemoveAt(最近);
                    曲线.keys = 列表.ToArray();
                    选中点 = -1;
                }
            }
            else
            {
                int 新点 = 曲线.AddKey(时间, 值);
                曲线.SmoothTangents(新点, 0f);
                选中点 = 新点;
            }

            应用曲线(曲线);
            事件.Use();
            Repaint();
            return;
        }

        if (事件.type == EventType.MouseDown && 事件.button == 0)
        {
            if (选中点 >= 0)
            {
                int 手柄 = 找最近手柄(曲线, 选中点, 鼠标, 绘图区, 时长, 纵轴最大);

                if (手柄 != 0)
                {
                    Undo.RecordObject(目标, "调整难度曲线斜率");
                    拖动手柄 = 手柄;
                    正在拖手柄 = true;
                    事件.Use();
                    return;
                }
            }

            int 最近 = 找最近点(曲线, 鼠标, 绘图区, 时长, 纵轴最大);

            if (最近 >= 0)
            {
                Undo.RecordObject(目标, "拖动难度曲线点");
                拖动点 = 最近;
                选中点 = 最近;
                正在拖动 = true;
                事件.Use();
            }
            else
            {
                选中点 = -1;
                Repaint();
            }

            return;
        }

        if (事件.type == EventType.MouseDrag && 正在拖手柄)
        {
            更新手柄(曲线, 选中点, 拖动手柄, 时间, 值, 时长);
            事件.Use();
            Repaint();
            return;
        }

        if (事件.type == EventType.MouseDrag && 正在拖动 && 拖动点 >= 0)
        {
            Keyframe[] 键 = 曲线.keys;

            if (拖动点 < 键.Length)
            {
                float 最小时间 = 拖动点 > 0 ? 键[拖动点 - 1].time + 0.01f : 0f;
                float 最大时间 = 拖动点 < 键.Length - 1 ? 键[拖动点 + 1].time - 0.01f : 时长;

                Keyframe 键帧 = 键[拖动点];
                键帧.time = Mathf.Clamp(时间, 最小时间, Mathf.Max(最小时间, 最大时间));
                键帧.value = 值;
                键[拖动点] = 键帧;
                曲线.keys = 键;

                应用曲线(曲线);
            }

            事件.Use();
            Repaint();
            return;
        }

        if (事件.type == EventType.MouseUp && 正在拖动)
        {
            正在拖动 = false;
            拖动点 = -1;
            事件.Use();
            Repaint();
        }
    }

    private float 手柄时间(Keyframe[] 键, int 索引, bool 左侧, float 时长)
    {
        Keyframe 键帧 = 键[索引];
        float 最大手柄 = 时长 * 0.05f;

        if (左侧)
        {
            float 前时间 = 索引 > 0 ? 键[索引 - 1].time : 0f;
            float 距离 = Mathf.Min(最大手柄, Mathf.Max(1f, (键帧.time - 前时间) * 0.4f));
            return Mathf.Max(0f, 键帧.time - 距离);
        }
        else
        {
            float 后时间 = 索引 < 键.Length - 1 ? 键[索引 + 1].time : 时长;
            float 距离 = Mathf.Min(最大手柄, Mathf.Max(1f, (后时间 - 键帧.time) * 0.4f));
            return Mathf.Min(时长, 键帧.time + 距离);
        }
    }

    private int 找最近手柄(AnimationCurve 曲线, int 索引, Vector2 鼠标, Rect 绘图区, float 时长, float 纵轴最大)
    {
        Keyframe[] 键 = 曲线.keys;

        if (索引 < 0 || 索引 >= 键.Length)
        {
            return 0;
        }

        Keyframe 键帧 = 键[索引];
        float 左时间 = 手柄时间(键, 索引, true, 时长);
        float 右时间 = 手柄时间(键, 索引, false, 时长);
        float 左值 = 键帧.value + 键帧.inTangent * (左时间 - 键帧.time);
        float 右值 = 键帧.value + 键帧.outTangent * (右时间 - 键帧.time);

        Vector2 左手柄 = 时间值转屏幕(左时间, 左值, 绘图区, 时长, 纵轴最大);
        Vector2 右手柄 = 时间值转屏幕(右时间, 右值, 绘图区, 时长, 纵轴最大);

        if (Vector2.Distance(鼠标, 左手柄) < 11f)
        {
            return 1;
        }

        if (Vector2.Distance(鼠标, 右手柄) < 11f)
        {
            return 2;
        }

        return 0;
    }

    private void 更新手柄(AnimationCurve 曲线, int 索引, int 手柄, float 时间, float 值, float 时长)
    {
        Keyframe[] 键 = 曲线.keys;

        if (索引 < 0 || 索引 >= 键.Length)
        {
            return;
        }

        Keyframe 键帧 = 键[索引];

        if (手柄 == 1)
        {
            float 最小时间 = 索引 > 0 ? 键[索引 - 1].time + 0.001f : 0f;
            float 新时间 = Mathf.Clamp(时间, 最小时间, 键帧.time - 0.001f);
            float dx = Mathf.Max(0.001f, 键帧.time - 新时间);
            键帧.inTangent = Mathf.Clamp((键帧.value - 值) / dx, -1000f, 1000f);
        }
        else if (手柄 == 2)
        {
            float 最大时间 = 索引 < 键.Length - 1 ? 键[索引 + 1].time - 0.001f : 时长;
            float 新时间 = Mathf.Clamp(时间, 键帧.time + 0.001f, 最大时间);
            float dx = Mathf.Max(0.001f, 新时间 - 键帧.time);
            键帧.outTangent = Mathf.Clamp((值 - 键帧.value) / dx, -1000f, 1000f);
        }

        键[索引] = 键帧;
        曲线.keys = 键;
        AnimationUtility.SetKeyLeftTangentMode(曲线, 索引, AnimationUtility.TangentMode.Free);
        AnimationUtility.SetKeyRightTangentMode(曲线, 索引, AnimationUtility.TangentMode.Free);
        应用曲线(曲线);
    }

    private int 找最近点(AnimationCurve 曲线, Vector2 鼠标, Rect 绘图区, float 时长, float 纵轴最大)
    {
        Keyframe[] 键 = 曲线.keys;
        int 最近 = -1;
        float 最近距离 = 12f;

        for (int i = 0; i < 键.Length; i++)
        {
            Vector2 点 = 时间值转屏幕(键[i].time, 键[i].value, 绘图区, 时长, 纵轴最大);
            float 距离 = Vector2.Distance(鼠标, 点);

            if (距离 < 最近距离)
            {
                最近距离 = 距离;
                最近 = i;
            }
        }

        return 最近;
    }

    private void 应用曲线(AnimationCurve 曲线)
    {
        曲线属性.animationCurveValue = 曲线;
        序列对象.ApplyModifiedProperties();
        EditorUtility.SetDirty(目标);
        SceneView.RepaintAll();
    }

    private void 绘制参数()
    {
        EditorGUILayout.LabelField("横轴与上限", EditorStyles.boldLabel);
        EditorGUILayout.Slider(曲线最大时间, 60f, 3600f, new GUIContent("最大时间(秒)", "曲线横轴范围; 1200 = 20分钟"));
        EditorGUILayout.Slider(最大每秒, 10f, 5000f, new GUIContent("每秒上限", "1000 = 0.1 秒 100 只"));
        EditorGUILayout.IntSlider(单帧最多生成, 1, 100, new GUIContent("单帧最多生成", "防止一帧生成太多"));
        EditorGUILayout.IntSlider(数量上限, 20, 3000, new GUIContent("数量上限", "场上同时存在的小怪上限"));

        AnimationCurve 曲线 = 曲线属性.animationCurveValue;
        EditorGUILayout.LabelField("曲线点数量：" + (曲线 != null ? 曲线.length : 0));

        if (曲线 != null && 选中点 >= 0 && 选中点 < 曲线.length)
        {
            Keyframe 键帧 = 曲线.keys[选中点];
            EditorGUILayout.LabelField(
                "选中点 " + 选中点 + "：t=" + 键帧.time.ToString("0.0") + "s，值=" + 键帧.value.ToString("0.0")
                + "/s，左斜率=" + 键帧.inTangent.ToString("0.00") + "，右斜率=" + 键帧.outTangent.ToString("0.00"));
        }
        else
        {
            EditorGUILayout.LabelField("选中点：未选中（左键点一个点位后可拖绿/蓝手柄）");
        }
    }

    private void 绘制按钮()
    {
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("应用并写入场景", GUILayout.Height(30f)))
        {
            序列对象.ApplyModifiedProperties();
            EditorUtility.SetDirty(目标);
            SceneView.RepaintAll();
        }

        if (GUILayout.Button("恢复默认曲线", GUILayout.Height(30f)))
        {
            Undo.RecordObject(目标, "重置难度曲线");
            曲线属性.animationCurveValue = 默认曲线();
            曲线最大时间.floatValue = 1200f;
            最大每秒.floatValue = 1000f;
            单帧最多生成.intValue = 50;
            数量上限.intValue = 600;
            序列对象.ApplyModifiedProperties();
            EditorUtility.SetDirty(目标);
            SceneView.RepaintAll();
        }

        if (GUILayout.Button("选中场景刷怪器", GUILayout.Height(30f)))
        {
            Selection.activeGameObject = 目标.gameObject;
            EditorGUIUtility.PingObject(目标.gameObject);
        }

        EditorGUILayout.EndHorizontal();
    }
}
#endif
