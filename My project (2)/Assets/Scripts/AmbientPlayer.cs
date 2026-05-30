using UnityEngine;

/// <summary>
/// AmbientPlayer（环境音播放器 + 全局一次性音效播放器）
/// Features（功能）:
///   1. Keeps ambient audio across scenes（环境音跨场景持续）
///   2. Provides PlayOneShot for cross-scene SFX（提供跨场景音效播放接口）
/// Mount on: AmbientPlayer GameObject with AudioSource
/// 挂载于：带有 AudioSource 的 AmbientPlayer 物体
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AmbientPlayer : MonoBehaviour
{
    // Global singleton instance（全局单例实例）
    public static AmbientPlayer Instance { get; private set; }

    // The ambient AudioSource (background loop)
    // 环境音音源，用于循环背景音
    private AudioSource ambientSource;

    // Dedicated AudioSource for one-shot SFX
    // 专用一次性音效音源，与环境音分离，互不干扰
    private AudioSource sfxSource;

    void Awake()
    {
        // Singleton guard（单例守卫）：如果已存在，则销毁自己
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Persist across scenes（跨场景保留）
        DontDestroyOnLoad(gameObject);

        // Get the ambient audio source from inspector
        // 获取自身组件上的环境音音源（由检查器面板配置）
        ambientSource = GetComponent<AudioSource>();

        // Create a separate audio source for SFX
        // 自动创建一个独立的音源用于一次性音效
        // 这样 SFX 不会和环境音冲突，互不打断
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;   // 不自动播放
        sfxSource.loop = false;          // 不循环
        sfxSource.spatialBlend = 0f;     // 2D 音效（不受位置影响）
    }

    /// <summary>
    /// Play a one-shot sound effect that survives scene loads
    /// 播放一次性音效（跨场景不中断）
    /// 任何脚本调用：AmbientPlayer.Instance.PlaySFX(clip);
    /// </summary>
    /// <param name="clip">要播放的音频片段</param>
    /// <param name="volume">音量（0~1），默认 1</param>
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        if (sfxSource == null) return;

        // PlayOneShot 不会打断已经在播的音效，可叠加多个
        sfxSource.PlayOneShot(clip, volume);
    }

    /// <summary>
    /// Change the ambient loop audio at runtime
    /// 运行时切换环境音（如进入恐怖场景时换更阴森的音）
    /// </summary>
    /// <param name="newClip">新的环境音片段</param>
    /// <param name="volume">音量（0~1），默认 0.4</param>
    public void ChangeAmbient(AudioClip newClip, float volume = 0.4f)
    {
        if (ambientSource == null) return;

        ambientSource.Stop();
        ambientSource.clip = newClip;
        ambientSource.volume = volume;
        ambientSource.loop = true;

        if (newClip != null)
        {
            ambientSource.Play();
        }
    }

    /// <summary>
    /// Stop ambient audio（停止环境音）
    /// </summary>
    public void StopAmbient()
    {
        if (ambientSource != null) ambientSource.Stop();
    }
}