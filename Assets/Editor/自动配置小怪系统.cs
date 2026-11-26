#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性自动配置 MySecondGame 的小怪系统:
/// 1. 给场景里的「小怪（普通）」挂 小怪 脚本并保存成 prefab;
/// 2. 创建「刷怪器」对象并设置模板/主角;
/// 3. 给主角的 发射子弹 设置子弹攻击力;
/// 4. 给子弹 prefab 的 Collider 勾 Is Trigger、设置默认攻击力.
/// 编译后自动执行一次, 用 EditorPrefs 防止重复.
/// </summary>
[InitializeOnLoad]
public static class 自动配置小怪系统
{
    private const string 已配置键 = "MySecondGame_小怪系统_已配置_v4";
    private const string 小怪Prefab路径 = "Assets/实体/小怪（普通）.prefab";
    private const string 子弹Prefab路径 = "Assets/实体/攻击1（子弹）.prefab";

    static 自动配置小怪系统()
    {
        EditorApplication.update += 轮询配置;
    }

    private static void 轮询配置()
    {
        if (EditorPrefs.GetBool(已配置键, false))
        {
            EditorApplication.update -= 轮询配置;
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        bool 成功 = 配置();

        if (!成功)
        {
            return;
        }

        EditorPrefs.SetBool(已配置键, true);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.update -= 轮询配置;
        Debug.Log("小怪系统自动配置完成并已保存场景: 小怪脚本已挂、prefab已生成、刷怪器已创建、主角生命已挂、子弹攻击力/Trigger已设置。");
    }

    private static bool 配置()
    {
        GameObject 小怪对象 = GameObject.Find("小怪（普通）");
        GameObject 主角对象 = GameObject.Find("主角");

        if (小怪对象 == null || 主角对象 == null)
        {
            return false;
        }

        if (小怪对象.GetComponent<小怪>() == null)
        {
            小怪对象.AddComponent<小怪>();
        }

        Rigidbody2D 小怪刚体 = 小怪对象.GetComponent<Rigidbody2D>();

        if (小怪刚体 != null)
        {
            小怪刚体.gravityScale = 0f;
            小怪刚体.freezeRotation = false;
        }

        GameObject 小怪Prefab = PrefabUtility.SaveAsPrefabAsset(小怪对象, 小怪Prefab路径);
        小怪对象.SetActive(false);

        GameObject 刷怪器对象 = GameObject.Find("刷怪器");

        if (刷怪器对象 == null)
        {
            刷怪器对象 = new GameObject("刷怪器");
        }

        刷怪器 刷怪组件 = 刷怪器对象.GetComponent<刷怪器>();

        if (刷怪组件 == null)
        {
            刷怪组件 = 刷怪器对象.AddComponent<刷怪器>();
        }

        SerializedObject 刷怪序列 = new SerializedObject(刷怪组件);
        刷怪序列.FindProperty("怪物模板").objectReferenceValue = 小怪Prefab;
        刷怪序列.FindProperty("主角").objectReferenceValue = 主角对象.transform;
        刷怪序列.FindProperty("生成间隔").floatValue = 2f;
        刷怪序列.FindProperty("离屏边距").floatValue = 1.5f;
        刷怪序列.FindProperty("最大数量").intValue = 20;
        刷怪序列.ApplyModifiedProperties();

        发射子弹 发射组件 = 主角对象.GetComponent<发射子弹>();

        if (发射组件 != null)
        {
            SerializedObject 发射序列 = new SerializedObject(发射组件);
            发射序列.FindProperty("子弹攻击力").floatValue = 10f;
            发射序列.ApplyModifiedProperties();
        }

        主角生命 生命 = 主角对象.GetComponent<主角生命>();

        if (生命 == null)
        {
            生命 = 主角对象.AddComponent<主角生命>();
        }

        SerializedObject 生命序列 = new SerializedObject(生命);
        生命序列.FindProperty("最大生命值").floatValue = 5f;
        生命序列.FindProperty("受伤无敌时间").floatValue = 0.8f;
        生命序列.FindProperty("受伤闪烁").boolValue = true;
        生命序列.ApplyModifiedProperties();

        if (主角对象.GetComponent<主角生命显示>() == null)
        {
            主角对象.AddComponent<主角生命显示>();
        }

        配置子弹Prefab();
        return true;
    }

    private static void 配置子弹Prefab()
    {
        GameObject 子弹Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(子弹Prefab路径);

        if (子弹Prefab == null)
        {
            return;
        }

        foreach (Collider2D 碰撞 in 子弹Prefab.GetComponentsInChildren<Collider2D>(true))
        {
            碰撞.isTrigger = true;
        }

        Rigidbody2D 刚体 = 子弹Prefab.GetComponent<Rigidbody2D>();

        if (刚体 != null)
        {
            刚体.bodyType = RigidbodyType2D.Kinematic;
            刚体.gravityScale = 0f;
        }

        子弹 子弹组件 = 子弹Prefab.GetComponent<子弹>();

        if (子弹组件 != null)
        {
            SerializedObject 子弹序列 = new SerializedObject(子弹组件);
            子弹序列.FindProperty("默认攻击力").floatValue = 10f;
            子弹序列.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(子弹Prefab);
        AssetDatabase.SaveAssets();
    }
}
#endif
