using UnityEngine;

/// <summary>
/// Interactable（可交互物品）
/// Features（功能）:
///   - Player triggers via E key（玩家按 E 触发）
///   - Single or multi-line dialogue（单句或多句对话）
///   - Optional hint UI and interact sound（可选提示 UI 和交互音效）
/// Mount on（挂载于）: Any interactable object（任何可交互物体）
/// Requirements（要求）: Tag=Interactable, Collider2D with Is Trigger
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Interactable : MonoBehaviour
{
    [Header("Dialogue Mode（对话模式）")]
    [Tooltip("勾选则使用多句对话（Dialogue Lines），否则使用单句（Dialogue Message）")]
    public bool useMultiLineDialogue = false;

    [Header("Single Line（单句对话，旧版兼容）")]
    [TextArea(3, 6)]
    [Tooltip("玩家按 E 后显示的单句对话")]
    public string dialogueMessage = "这是一只旧柜子……柜门紧闭，缝隙里飘出一股潮湿的气味。";

    [Header("Multi-Line（多句对话）")]
    [Tooltip("多句对话内容（启用 useMultiLineDialogue 时生效）")]
    public DialogueLine[] dialogueLines;

    [Header("Optional: Hint UI（可选：提示 UI）")]
    [Tooltip("玩家进入范围时显示的物体（如 HintRoot）")]
    public GameObject hintObject;

    [Header("Optional: Sound（可选：音效）")]
    [Tooltip("交互时播放的音效")]
    public AudioClip interactSound;

    // Private state（私有状态）
    private bool playerInRange = false;
    private AudioSource audioSource;

    void Awake()
    {
        // Force collider to be trigger（强制 Collider 是 Trigger）
        Collider2D col = GetComponent<Collider2D>();
        if (!col.isTrigger)
        {
            Debug.LogWarning($"[Interactable] {name} 的 Collider2D 未勾 Is Trigger，已自动开启。");
            col.isTrigger = true;
        }

        if (hintObject != null) hintObject.SetActive(false);

        // Prepare audio source if needed（按需准备音源）
        if (interactSound != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
    }

    void Update()
    {
        if (playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            // Safety: DialogueManager must exist（安全检查）
            if (DialogueManager.Instance == null)
            {
                Debug.LogError("[Interactable] 场景中没有 DialogueManager！");
                return;
            }

            // Skip if dialogue already active（已有对话则忽略）
            if (DialogueManager.Instance.IsDialogueActive) return;

            // Trigger dialogue（触发对话）
            if (useMultiLineDialogue && dialogueLines != null && dialogueLines.Length > 0)
            {
                DialogueManager.Instance.ShowDialogueLines(dialogueLines);
            }
            else
            {
                DialogueManager.Instance.ShowDialogue(dialogueMessage);
            }

            // Play sound via AmbientPlayer (cross-scene safe)
            // 通过 AmbientPlayer 播放音效（跨场景安全）
            if (interactSound != null)
            {
                if (AmbientPlayer.Instance != null)
                {
                    AmbientPlayer.Instance.PlaySFX(interactSound, 1f);
                }
                else if (audioSource != null)
                {
                    audioSource.PlayOneShot(interactSound);
                }
            }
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