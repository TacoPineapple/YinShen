using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// SceneDoor（场景门）：玩家进入触发范围按 E 切换场景
/// Features（功能）:
///   - Door sound via AmbientPlayer (cross-scene safe)（开门音效跨场景不中断）
///   - Optional transition dialogue（可选过渡对话）
///   - Target spawn point support（支持指定目标出生点）
///   - Black screen fade transition（黑屏淡入淡出过渡）
/// Mount on: Door GameObject（挂载于：门物体）
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SceneDoor : MonoBehaviour
{
    [Header("Target Scene（目标场景）")]
    [Tooltip("目标场景名，必须已加入 Build Settings")]
    public string targetSceneName = "Room2";

    [Tooltip("目标场景里要出现在哪个 SpawnPoint（按 spawnId 匹配）")]
    public string targetSpawnId = "FromRoom1";

    [Header("Hint UI（提示界面，可选）")]
    public GameObject hintObject;

    [Header("Enter Message（进入文字，可选）")]
    [TextArea]
    public string enterMessage = "你推开了房门……";

    [Header("Door Sound（开门音效，可选）")]
    public AudioClip doorSound;

    [Range(0f, 1f)]
    public float doorSoundVolume = 1f;

    [Header("Delay Settings（延迟设置）")]
    [Tooltip("按 E 后等待多久开始淡出黑屏（秒），让玩家听到开门声开头")]
    public float preFadeDelay = 0.3f;

    [Tooltip("黑屏淡出持续时间（秒）")]
    public float fadeOutDuration = 0.8f;

    // Private state（私有状态）
    private bool playerInRange = false;
    private bool isLoading = false;
    private AudioSource fallbackAudioSource;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (!col.isTrigger)
        {
            Debug.LogWarning($"[SceneDoor] {name} 的 Collider2D 未勾 Is Trigger，已自动开启。");
            col.isTrigger = true;
        }

        if (hintObject != null) hintObject.SetActive(false);
    }

    void Update()
    {
        if (playerInRange && Input.GetKeyDown(KeyCode.E) && !isLoading)
        {
            if (string.IsNullOrEmpty(targetSceneName))
            {
                Debug.LogError("[SceneDoor] 未设置目标场景名！");
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                Debug.LogError($"[SceneDoor] 场景 [{targetSceneName}] 未加入 Build Settings！");
                return;
            }

            isLoading = true;

            // Store spawn id for next scene（存储目标出生点 ID）
            SceneTransitionData.TargetSpawnId = targetSpawnId;

            // Play door sound（播放开门音效）
            PlayDoorSound();

            // Show transition message（显示过渡对话）
            if (!string.IsNullOrEmpty(enterMessage) && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.ShowDialogue(enterMessage);
            }

            // After short delay, start fade out then load scene
            // 短暂延迟后开始淡出 → 黑屏完成后加载场景
            Invoke(nameof(StartFadeAndLoad), preFadeDelay);
        }
    }

    /// <summary>
    /// Start fade-out, then load target scene when fade completes
    /// 开始淡出黑屏，黑屏完成后加载目标场景
    /// </summary>
    private void StartFadeAndLoad()
    {
        if (SceneFader.Instance != null)
        {
            // Fade out, then in callback load the scene
            // 淡出 → 在回调里加载场景（新场景的 SceneFader 会自动 FadeIn）
            SceneFader.Instance.FadeOut(fadeOutDuration, LoadTargetScene);
        }
        else
        {
            // No SceneFader → just load directly（没有 Fader 就直接切）
            Debug.LogWarning("[SceneDoor] 场景里没有 SceneFader，将无淡出效果直接切换。");
            LoadTargetScene();
        }
    }

    private void LoadTargetScene()
    {
        SceneManager.LoadScene(targetSceneName);
    }

    private void PlayDoorSound()
    {
        if (doorSound == null) return;

        if (AmbientPlayer.Instance != null)
        {
            AmbientPlayer.Instance.PlaySFX(doorSound, doorSoundVolume);
        }
        else
        {
            Debug.LogWarning("[SceneDoor] 场景里没有 AmbientPlayer，开门音效可能被切场景打断！");
            if (fallbackAudioSource == null)
            {
                fallbackAudioSource = GetComponent<AudioSource>();
                if (fallbackAudioSource == null)
                {
                    fallbackAudioSource = gameObject.AddComponent<AudioSource>();
                    fallbackAudioSource.playOnAwake = false;
                    fallbackAudioSource.spatialBlend = 0f;
                }
            }
            fallbackAudioSource.PlayOneShot(doorSound, doorSoundVolume);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (hintObject != null) hintObject.SetActive(true);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (hintObject != null) hintObject.SetActive(false);
        }
    }
}