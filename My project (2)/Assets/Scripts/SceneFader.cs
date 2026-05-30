using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// SceneFader（场景淡入淡出器）
/// Features（功能）:
///   - Black screen fade in/out（黑屏淡入淡出）
///   - Auto fade-in on every scene load（每次场景加载完成都自动淡入）
///   - Cross-scene persistent via DontDestroyOnLoad on its root Canvas
/// Mount on: FadePanel（挂载于 FadePanel）
/// </summary>
[RequireComponent(typeof(Image))]
public class SceneFader : MonoBehaviour
{
    // Global singleton（全局单例）
    public static SceneFader Instance { get; private set; }

    [Header("Fade Settings（淡入淡出参数）")]
    [Tooltip("淡入/淡出默认时长（秒）")]
    public float defaultFadeDuration = 0.8f;

    // Image used for the black overlay（黑色遮罩图片）
    private Image fadeImage;

    // Current running fade coroutine（当前淡入淡出协程引用）
    private Coroutine currentFade;

    void Awake()
    {
        // Singleton guard（单例守卫）
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Ensure root Canvas persists（确保根 Canvas 跨场景保留）
        // 注意：DontDestroyOnLoad 必须作用于根物体
        DontDestroyOnLoad(transform.root.gameObject);

        fadeImage = GetComponent<Image>();

        // Start fully black so the first scene fades in nicely
        // 启动时设为全黑，让第一个场景也有淡入效果
        SetAlpha(1f);
        fadeImage.enabled = true;

        // Subscribe to scene loaded event（订阅场景加载完成事件）
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        // First scene fade-in（游戏启动时的第一次淡入）
        FadeIn();
    }

    void OnDestroy()
    {
        // Unsubscribe to avoid memory leak（取消订阅，防止内存泄漏）
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// Called every time a scene finishes loading
    /// 每次新场景加载完成时被调用
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Auto fade-in after scene loads（场景加载完后自动淡入）
        // 注意：跳过游戏启动的第一次（因为 Start() 已经会做了）
        // 但实际上 SceneManager.sceneLoaded 在 Awake 之前就已经订阅了，
        // 启动场景也会触发一次，所以这里直接执行 FadeIn 即可
        FadeIn();

        Debug.Log($"[SceneFader] 场景 [{scene.name}] 加载完成，开始淡入");
    }

    /// <summary>
    /// Fade from black to transparent（从黑变透明，让画面显现）
    /// </summary>
    public void FadeIn(float duration = -1f)
    {
        if (duration < 0f) duration = defaultFadeDuration;
        StartFade(GetCurrentAlpha(), 0f, duration, null);
    }

    /// <summary>
    /// Fade from transparent to black（从透明变黑，遮挡画面）
    /// </summary>
    public void FadeOut(float duration = -1f, System.Action onComplete = null)
    {
        if (duration < 0f) duration = defaultFadeDuration;
        StartFade(GetCurrentAlpha(), 1f, duration, onComplete);
    }

    private void StartFade(float from, float to, float duration, System.Action onComplete)
    {
        if (currentFade != null) StopCoroutine(currentFade);
        currentFade = StartCoroutine(FadeRoutine(from, to, duration, onComplete));
    }

    private IEnumerator FadeRoutine(float from, float to, float duration, System.Action onComplete)
    {
        // Make sure image is enabled（确保图片启用）
        fadeImage.enabled = true;
        SetAlpha(from);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            // Use unscaledDeltaTime so it works even when Time.timeScale=0 (paused)
            // 用 unscaledDeltaTime，保证暂停状态下也能正常淡入淡出
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetAlpha(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetAlpha(to);

        // When fully transparent, disable to save raycast cost
        // 完全透明时禁用，节省点性能（同时不挡 UI 点击）
        if (Mathf.Approximately(to, 0f))
        {
            fadeImage.enabled = false;
        }

        currentFade = null;
        onComplete?.Invoke();
    }

    private void SetAlpha(float a)
    {
        Color c = fadeImage.color;
        c.a = a;
        fadeImage.color = c;
    }

    private float GetCurrentAlpha()
    {
        return fadeImage.color.a;
    }
}