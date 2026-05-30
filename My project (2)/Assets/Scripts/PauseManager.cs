using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// PauseManager（暂停管理器）
/// Features（功能）:
///   - Press ESC to toggle pause（按 ESC 切换暂停）
///   - Time.timeScale = 0 when paused（暂停时时间停止）
///   - Resume / Main Menu / Quit buttons（继续/主菜单/退出按钮）
///   - Survives scene loads via parent Canvas DontDestroyOnLoad
///     通过父 Canvas 的跨场景持久保留
/// 
/// IMPORTANT（重要）:
///   This script should be mounted on Canvas (always active),
///   NOT on PausePanel (which is disabled by default).
///   此脚本应挂载于 Canvas（始终激活），
///   而不是 PausePanel（默认是隐藏的，会导致 Update 不运行）
/// </summary>
public class PauseManager : MonoBehaviour
{
    // Global singleton（全局单例）
    public static PauseManager Instance { get; private set; }

    [Header("UI References（UI 引用，必填）")]
    [Tooltip("整个暂停面板（拖入 PausePanel 物体）")]
    public GameObject pausePanel;

    [Header("Buttons（按钮引用）")]
    [Tooltip("继续按钮")]
    public Button resumeButton;

    [Tooltip("回到主菜单按钮")]
    public Button mainMenuButton;

    [Tooltip("退出游戏按钮")]
    public Button quitButton;

    [Header("Settings（设置）")]
    [Tooltip("主菜单场景名（如果有的话），暂时填启动场景")]
    public string mainMenuSceneName = "Room1";

    [Tooltip("是否允许在对话播放时暂停（false 表示对话中按 ESC 无效）")]
    public bool allowPauseDuringDialogue = true;

    [Header("Debug（调试）")]
    [Tooltip("是否输出调试日志（确认无误后可以关闭）")]
    public bool enableDebugLog = true;

    // Pause state（暂停状态）
    public bool IsPaused { get; private set; }

    void Awake()
    {
        // Singleton guard（单例守卫）：场景中已存在则销毁自己
        if (Instance != null && Instance != this)
        {
            if (enableDebugLog) Debug.Log("[PauseManager] 已存在实例，销毁重复的 PauseManager");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (enableDebugLog) Debug.Log("[PauseManager] Awake 初始化完成，挂载于：" + gameObject.name);

        // Safety check（安全检查）：pausePanel 字段必须拖好
        if (pausePanel == null)
        {
            Debug.LogError("[PauseManager] pausePanel 字段未设置！请在 Inspector 中拖入 PausePanel 物体！");
        }
        else
        {
            // Hide panel at start（启动时隐藏面板）
            pausePanel.SetActive(false);
            if (enableDebugLog) Debug.Log("[PauseManager] PausePanel 已设置为隐藏状态");
        }

        IsPaused = false;
    }

    void Start()
    {
        if (enableDebugLog) Debug.Log("[PauseManager] Start：开始绑定按钮事件");

        // Bind button click events（绑定按钮点击事件）
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(OnResumeClick);
            if (enableDebugLog) Debug.Log("[PauseManager] 继续按钮已绑定");
        }
        else
        {
            Debug.LogWarning("[PauseManager] resumeButton 未设置");
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveAllListeners();
            mainMenuButton.onClick.AddListener(OnMainMenuClick);
            if (enableDebugLog) Debug.Log("[PauseManager] 主菜单按钮已绑定");
        }
        else
        {
            Debug.LogWarning("[PauseManager] mainMenuButton 未设置");
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitClick);
            if (enableDebugLog) Debug.Log("[PauseManager] 退出按钮已绑定");
        }
        else
        {
            Debug.LogWarning("[PauseManager] quitButton 未设置");
        }
    }

    void Update()
    {
        // Detect ESC key（检测 ESC 键）
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (enableDebugLog) Debug.Log("[PauseManager] 【调试】检测到 ESC 按下，当前 IsPaused=" + IsPaused);
            TogglePause();
        }
    }

    /// <summary>
    /// Toggle pause state（切换暂停状态）
    /// </summary>
    public void TogglePause()
    {
        // Optional: block pause during dialogue（如果设置了不允许对话中暂停则跳过）
        if (!allowPauseDuringDialogue
            && DialogueManager.Instance != null
            && DialogueManager.Instance.IsDialogueActive)
        {
            if (enableDebugLog) Debug.Log("[PauseManager] 当前正在对话，禁止暂停");
            return;
        }

        if (IsPaused) Resume();
        else Pause();
    }

    /// <summary>
    /// Enter pause state（进入暂停状态）
    /// </summary>
    public void Pause()
    {
        if (pausePanel == null)
        {
            Debug.LogError("[PauseManager] 无法暂停：pausePanel 字段未设置！");
            return;
        }

        IsPaused = true;
        pausePanel.SetActive(true);

        // Time.timeScale = 0 freezes physics, animations, Time.deltaTime
        // 把时间速度设为 0，物理 / 动画 / Time.deltaTime 全部冻结
        // 但 Time.unscaledDeltaTime 不受影响（用于 UI 动画、淡入淡出等）
        Time.timeScale = 0f;

        if (enableDebugLog) Debug.Log("[PauseManager] 已进入暂停状态");
    }

    /// <summary>
    /// Exit pause state（退出暂停状态）
    /// </summary>
    public void Resume()
    {
        IsPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;

        if (enableDebugLog) Debug.Log("[PauseManager] 已恢复游戏");
    }

    // ============ Button Callbacks（按钮回调）============

    private void OnResumeClick()
    {
        if (enableDebugLog) Debug.Log("[PauseManager] 点击了继续按钮");
        Resume();
    }

    private void OnMainMenuClick()
    {
        if (enableDebugLog) Debug.Log("[PauseManager] 点击了主菜单按钮");

        // Resume time before scene load to avoid frozen new scene
        // 切场景前恢复时间，避免新场景一片冻结
        Time.timeScale = 1f;
        IsPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);

        // Use SceneFader if available for smooth transition
        // 如果有 SceneFader 就用它做淡出过渡，更舒服
        if (SceneFader.Instance != null)
        {
            SceneFader.Instance.FadeOut(0.5f, () => SceneManager.LoadScene(mainMenuSceneName));
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void OnQuitClick()
    {
        Debug.Log("[PauseManager] 退出游戏 / Quit game");

#if UNITY_EDITOR
        // In editor, stop play mode（编辑器里停止播放模式）
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // In build, quit application（实际打包后退出程序）
        Application.Quit();
#endif
    }
}