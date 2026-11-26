#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class 创建大炮模块
{
    private const string 已配置键 = "MySecondGame_大炮模块_已配置_v8";
    private const string 大炮预制体路径 = "Assets/实体/模块_大炮.prefab";
    private const string 炮弹预制体路径 = "Assets/实体/炮弹.prefab";
    private const string 数据目录 = "Assets/Resources/模块";

    static 创建大炮模块()
    {
        EditorApplication.update += 轮询;
    }

    private static void 轮询()
    {
        if (EditorPrefs.GetBool(已配置键, false))
        {
            EditorApplication.update -= 轮询;
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        Sprite 大炮图 = Resources.Load<Sprite>("大炮");
        Sprite 箭塔图 = Resources.Load<Sprite>("箭塔");
        Sprite 金币图 = Resources.Load<Sprite>("金币");

        if (大炮图 == null)
        {
            return;
        }

        GameObject 箭塔预制体 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/实体/模块_箭塔.prefab");
        GameObject 金矿预制体 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/实体/模块_金矿.prefab");

        if (箭塔预制体 == null || 金矿预制体 == null)
        {
            return;
        }

        Sprite 底座图 = Resources.Load<Sprite>("箭塔底板");
        Sprite 炮管图 = Resources.Load<Sprite>("大炮炮管");
        Sprite 炮弹图 = Resources.Load<Sprite>("炮弹");

        if (底座图 == null) 底座图 = 大炮图;
        if (炮管图 == null) 炮管图 = 大炮图;
        if (炮弹图 == null) 炮弹图 = 大炮图;

        GameObject 炮弹预制体 = 创建炮弹预制体(炮弹图);

        if (炮弹预制体 != null)
        {
            const string 资源炮弹 = "Assets/Resources/炮弹.prefab";
            AssetDatabase.DeleteAsset(资源炮弹);
            AssetDatabase.CopyAsset(炮弹预制体路径, 资源炮弹);
        }

        GameObject 大炮预制体 = 创建大炮预制体(底座图, 炮管图, 炮弹预制体);

        模块定义 箭塔定义 = 创建定义("模块定义_箭塔", "箭塔", "自动索敌, 穿透箭矢", 箭塔图, 箭塔预制体, 100, 3, 4, new[] { 100, 200, 800 });
        模块定义 金矿定义 = 创建定义("模块定义_金矿", "金矿", "按等级持续产出金币", 金币图, 金矿预制体, 50, 3, 4, new[] { 100, 200, 800 });
        模块定义 大炮定义 = 创建定义("模块定义_大炮", "大炮", "范围伤害, 自动转向", 大炮图, 大炮预制体, 300, 5, 5, new[] { 300, 600, 1200, 2400 });

        GameObject 商店对象 = GameObject.Find("商店系统");

        if (商店对象 != null)
        {
            商店系统 商店 = 商店对象.GetComponent<商店系统>();

            if (商店 != null)
            {
                SerializedObject 序列 = new SerializedObject(商店);
                SerializedProperty 列表 = 序列.FindProperty("可购买模块");

                if (列表 != null)
                {
                    列表.arraySize = 3;
                    列表.GetArrayElementAtIndex(0).objectReferenceValue = 箭塔定义;
                    列表.GetArrayElementAtIndex(1).objectReferenceValue = 金矿定义;
                    列表.GetArrayElementAtIndex(2).objectReferenceValue = 大炮定义;
                    序列.ApplyModifiedProperties();
                }
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorPrefs.SetBool(已配置键, true);
        EditorApplication.update -= 轮询;
        Debug.Log("大炮模块已创建并加入商店: 300金币 / 5血 / 范围伤害。");
    }

    private static GameObject 创建炮弹预制体(Sprite 图)
    {
        GameObject 对象 = new GameObject("炮弹");
        SpriteRenderer 渲染 = 对象.AddComponent<SpriteRenderer>();
        渲染.sprite = 图;
        渲染.sortingOrder = 20;
        对象.transform.localScale = Vector3.one * 1.2f;

        Rigidbody2D 刚体 = 对象.AddComponent<Rigidbody2D>();
        刚体.gravityScale = 0f;
        刚体.bodyType = RigidbodyType2D.Kinematic;

        CircleCollider2D 碰撞 = 对象.AddComponent<CircleCollider2D>();
        碰撞.isTrigger = true;
        碰撞.radius = 0.12f;

        对象.AddComponent<炮弹>();

        GameObject 预制体 = PrefabUtility.SaveAsPrefabAsset(对象, 炮弹预制体路径);
        Object.DestroyImmediate(对象);
        return 预制体;
    }

    private static GameObject 创建大炮预制体(Sprite 底座图, Sprite 炮管图, GameObject 炮弹预制体)
    {
        GameObject 对象 = new GameObject("模块_大炮");
        SpriteRenderer 渲染 = 对象.AddComponent<SpriteRenderer>();
        渲染.sprite = 底座图;
        渲染.sortingOrder = 4;
        对象.transform.localScale = Vector3.one * 0.55f;

        BoxCollider2D 碰撞 = 对象.AddComponent<BoxCollider2D>();
        碰撞.isTrigger = true;
        碰撞.size = Vector2.one;

        模块生命 生命 = 对象.AddComponent<模块生命>();
        生命.初始化(null, null, 5);

        GameObject 炮管对象 = new GameObject("炮管");
        炮管对象.transform.SetParent(对象.transform, false);
        炮管对象.transform.localPosition = Vector3.zero;
        炮管对象.transform.localScale = Vector3.one;
        SpriteRenderer 炮管渲染 = 炮管对象.AddComponent<SpriteRenderer>();
        炮管渲染.sprite = 炮管图;
        炮管渲染.sortingOrder = 5;

        模块大炮 大炮 = 对象.AddComponent<模块大炮>();
        SerializedObject 序列 = new SerializedObject(大炮);
        SerializedProperty 炮弹属性 = 序列.FindProperty("炮弹模板");

        if (炮弹属性 != null)
        {
            炮弹属性.objectReferenceValue = 炮弹预制体;
            序列.ApplyModifiedProperties();
        }

        GameObject 预制体 = PrefabUtility.SaveAsPrefabAsset(对象, 大炮预制体路径);
        Object.DestroyImmediate(对象);
        return 预制体;
    }

    private static 模块定义 创建定义(string 文件名, string 名称, string 描述, Sprite 图标, GameObject 预制体,
        int 价格, int 生命值, int 最大等级, int[] 升级费用)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        if (!AssetDatabase.IsValidFolder(数据目录))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "模块");
        }

        string 路径 = 数据目录 + "/" + 文件名 + ".asset";
        模块定义 定义 = AssetDatabase.LoadAssetAtPath<模块定义>(路径);

        if (定义 == null)
        {
            定义 = ScriptableObject.CreateInstance<模块定义>();
            AssetDatabase.CreateAsset(定义, 路径);
        }

        定义.编号 = 文件名;
        定义.显示名称 = 名称;
        定义.描述 = 描述;
        定义.图标 = 图标;
        定义.预制体 = 预制体;
        定义.价格 = 价格;
        定义.生命值 = 生命值;
        定义.最大等级 = 最大等级;
        定义.升级费用 = 升级费用;

        EditorUtility.SetDirty(定义);
        return 定义;
    }
}
#endif
