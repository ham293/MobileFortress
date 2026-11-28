using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局音频: 背景音乐循环 + 短音效; 跨场景常驻, 自动从 Resources/Audio 加载.
/// </summary>
public class 音频管理 : MonoBehaviour
{
    private static 音频管理 实例;
    private static readonly Dictionary<string, AudioClip> 缓存 = new Dictionary<string, AudioClip>();

    private AudioSource 音乐源;
    private AudioSource 音效源;
    private string 当前音乐;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void 初始化()
    {
        if (实例 != null)
        {
            return;
        }

        GameObject 对象 = new GameObject("音频管理");
        DontDestroyOnLoad(对象);
        实例 = 对象.AddComponent<音频管理>();
    }

    private void Awake()
    {
        if (实例 != null && 实例 != this)
        {
            Destroy(gameObject);
            return;
        }

        实例 = this;
        DontDestroyOnLoad(gameObject);

        音乐源 = gameObject.AddComponent<AudioSource>();
        音乐源.loop = true;
        音乐源.playOnAwake = false;
        音乐源.spatialBlend = 0f;
        音乐源.volume = 0.35f;

        音效源 = gameObject.AddComponent<AudioSource>();
        音效源.playOnAwake = false;
        音效源.spatialBlend = 0f;
    }

    public static void 播放音乐(string 名称, float 音量 = 0.35f)
    {
        初始化();

        if (实例 == null || string.IsNullOrEmpty(名称))
        {
            return;
        }

        if (实例.当前音乐 == 名称 && 实例.音乐源.isPlaying)
        {
            return;
        }

        AudioClip 片段 = 加载(名称);

        if (片段 == null)
        {
            return;
        }

        实例.当前音乐 = 名称;
        实例.音乐源.clip = 片段;
        实例.音乐源.volume = Mathf.Clamp01(音量);
        实例.音乐源.Play();
    }

    public static void 停止音乐()
    {
        if (实例 == null)
        {
            return;
        }

        实例.当前音乐 = null;
        实例.音乐源.Stop();
    }

    public static void 播放音效(string 名称, float 音量 = 0.8f)
    {
        初始化();

        if (实例 == null || string.IsNullOrEmpty(名称))
        {
            return;
        }

        AudioClip 片段 = 加载(名称);

        if (片段 != null)
        {
            实例.音效源.PlayOneShot(片段, Mathf.Clamp01(音量));
        }
    }

    private static AudioClip 加载(string 名称)
    {
        if (缓存.TryGetValue(名称, out AudioClip 片段))
        {
            return 片段;
        }

        片段 = Resources.Load<AudioClip>("Audio/" + 名称);

        if (片段 != null)
        {
            缓存[名称] = 片段;
        }

        return 片段;
    }
}
