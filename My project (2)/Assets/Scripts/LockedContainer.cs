using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// LockedContainer（带锁容器）
/// Step interaction with key item inspection（用钥匙开锁的互动容器）
/// No key → normal investigation dialogue（没钥匙 → 调查对话）
/// Has key → choice panel（有钥匙 → 选项面板）
/// Then closeup view → click drawer → click envelope → acquire item → finish
/// 可复用：修改 requiredItemId/对话/图片/itemToAcquire 即可
/// Mount on: OldCabinet or any locked container（挂载于：柜子等带锁容器）
/// </summary>
public class LockedContainer : MonoBehaviour
{
    [Header("Required Item（需要的物品ID）")]
    [Tooltip("玩家必须有此物品才能进入开锁流程")]
    public string requiredItemId = "key_old_cabinet";

    [Header("Hint UI（靠近提示）")]
    public GameObject hintObject;

    [Header("No-Key Dialogue（没钥匙时的调查对话）")]
    [TextArea(3, 5)]
    public string investigationDialogue = "魏家伟：一个老式的樟木柜子，年代久远，木纹已经发黑了。";

    [Header("Choice Panel（选项面板）")]
    public GameObject choicePanel;
    public TextMeshProUGUI choiceDialogueText;
    public Button buttonOpen;
    public Button buttonStay;
    public string choiceText = "刚刚捡到的钥匙，要试试能不能打开吗？";
    public string buttonOpenText = "尝试打开";
    public string buttonStayText = "还有别的事要做";

    [Header("Closeup Panel（近景面板）")]
    public GameObject closeupPanel;
    public Image closeupImage;
    public Sprite closedSprite;    // 柜子关闭状态图
    public Sprite openSprite;      // 柜子打开状态图（内有信封）

    [Header("Clickable Areas（可点击区域）")]
    public Button drawerButton;    // 抽屉区域按钮
    public Button envelopeButton;  // 信封区域按钮
    public GameObject envelopeButtonObj;  // 信封按钮物体（用于显示/隐藏）

    [Header("Item to Acquire（拾取的信封物品）")]
    public Item itemToAcquire;

    [Header("Transition Overlay（过渡遮罩）")]
    public Image fadeOverlay;
    public float fadeDuration = 0.5f;

    [Header("Post-Dialogue（结束后的对话）")]
    [TextArea]
    public string postDialogue = "这封信是林叔送来的，在给他看看好了";

    [Header("Audio（音效）")]
    public AudioClip openSound;    // 柜子打开音效
    public AudioClip pickupSound;  // 拾取音效

    [Header("Debug（调试）")]
    public bool enableDebugLog = true;

    // Static flag for PlayerController to check（PlayerController 检查的静态标志）
    public static bool IsInSequence { get; private set; }

    // State machine（状态机）
    private bool playerInRange = false;
    private bool hasBeenOpened = false;  // 是否已被打开过
    private int sequenceStep = 0;  // 0=idle（空闲）, 1=choice（选项）, 2=closeup closed（近景关闭）, 3=closeup open（近景打开）, 4=end（结束）

    void Awake()
    {
        // Init all panels to hidden（初始化所有面板为隐藏）
        if (hintObject != null) hintObject.SetActive(false);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (closeupPanel != null) closeupPanel.SetActive(false);
        if (envelopeButtonObj != null) envelopeButtonObj.SetActive(false);
        if (fadeOverlay != null) fadeOverlay.color = new Color(0, 0, 0, 0);

        // Bind button events（绑定按钮事件）
        if (buttonOpen != null)
        {
            buttonOpen.onClick.AddListener(OnOpenClicked);
            TextMeshProUGUI openText = buttonOpen.GetComponentInChildren<TextMeshProUGUI>();
            if (openText != null) openText.text = buttonOpenText;
        }
        if (buttonStay != null)
        {
            buttonStay.onClick.AddListener(OnStayClicked);
            TextMeshProUGUI stayText = buttonStay.GetComponentInChildren<TextMeshProUGUI>();
            if (stayText != null) stayText.text = buttonStayText;
        }
        if (drawerButton != null) drawerButton.onClick.AddListener(OnDrawerClicked);
        if (envelopeButton != null) envelopeButton.onClick.AddListener(OnEnvelopeClicked);

        // Force collider as trigger（强制碰撞体为触发器）
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger) col.isTrigger = true;
    }

    void Update()
    {
        // Only respond when player is in range and not yet opened（只在玩家范围内且未打开时响应）
        if (!playerInRange || hasBeenOpened || IsInSequence) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            bool hasKey = InventoryManager.Instance != null && InventoryManager.Instance.HasItem(requiredItemId);

            if (hasKey)
            {
                // Has key → show choice panel directly（有钥匙 → 直接显示选项）
                ShowChoicePanel();
            }
            else
            {
                // No key → show investigation dialogue（没钥匙 → 显示调查对话）
                ShowInvestigationDialogue();
            }
        }
    }

    /// <summary>
    /// Show investigation dialogue when no key（没钥匙时显示调查对话）
    /// </summary>
    private void ShowInvestigationDialogue()
    {
        if (DialogueManager.Instance == null) return;
        Log("No key, showing investigation dialogue（没钥匙，显示调查对话）");
        IsInSequence = true;
        DialogueManager.Instance.ShowDialogue(investigationDialogue);
    }

    /// <summary>
    /// Show choice panel when has key（有钥匙时显示选项面板）
    /// </summary>
    private void ShowChoicePanel()
    {
        if (choicePanel == null) return;
        Log("Has key, showing choice panel（有钥匙，显示选项面板）");

        IsInSequence = true;
        if (hintObject != null) hintObject.SetActive(false);
        if (choiceDialogueText != null) choiceDialogueText.text = choiceText;
        choicePanel.SetActive(true);
        sequenceStep = 1;
    }

    // ============== Choice Button Callbacks（选项按钮回调）==============

    private void OnOpenClicked()
    {
        Log("Choice: try to open（选择：尝试打开）");
        sequenceStep = 2;
        if (choicePanel != null) choicePanel.SetActive(false);

        // Start fade to closeup（开始黑屏转场到近景）
        StartCoroutine(FadeToCloseup());
    }

    private void OnStayClicked()
    {
        Log("Choice: stay（选择：还有别的事要做）");
        EndSequence(false);
    }

    // ============== Closeup Flow（近景流程）==============

    /// <summary>
    /// Fade to black → show closeup → fade in（黑屏 → 显示近景 → 淡入）
    /// </summary>
    private IEnumerator FadeToCloseup()
    {
        // Fade to black（淡入黑屏）
        yield return StartCoroutine(Fade(0f, 1f, fadeDuration));

        // Show closeup with closed sprite（显示关闭状态的近景）
        if (closeupPanel != null) closeupPanel.SetActive(true);
        if (closeupImage != null && closedSprite != null) closeupImage.sprite = closedSprite;
        if (envelopeButtonObj != null) envelopeButtonObj.SetActive(false);

        // Fade in（淡出黑屏，显示近景）
        yield return StartCoroutine(Fade(1f, 0f, fadeDuration));

        Log("Closeup shown (closed state), waiting for drawer click（近景已显示，等待点击抽屉）");
        sequenceStep = 2;
    }

    /// <summary>
    /// Called when drawer area is clicked（点击抽屉区域时调用）
    /// </summary>
    private void OnDrawerClicked()
    {
        if (sequenceStep != 2) return;
        Log("Drawer clicked（点击抽屉）");

        // Play open sound（播放打开音效）
        if (openSound != null && AmbientPlayer.Instance != null)
            AmbientPlayer.Instance.PlaySFX(openSound, 0.8f);

        // Switch to open sprite（切换为打开状态的图片）
        if (closeupImage != null && openSprite != null)
            closeupImage.sprite = openSprite;

        // Show envelope button（显示信封按钮）
        if (envelopeButtonObj != null) envelopeButtonObj.SetActive(true);

        sequenceStep = 3;
        Log("Cabinet opened, waiting for envelope click（柜子已打开，等待点击信封）");
    }

    /// <summary>
    /// Called when envelope area is clicked（点击信封区域时调用）
    /// </summary>
    private void OnEnvelopeClicked()
    {
        if (sequenceStep != 3) return;
        Log("Envelope clicked, acquiring item（点击信封，拾取物品）");

        // Add item to inventory（将信封加入背包）
        if (itemToAcquire != null && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.AddItem(itemToAcquire);

            // Play pickup sound（播放拾取音效）
            if (pickupSound != null && AmbientPlayer.Instance != null)
                AmbientPlayer.Instance.PlaySFX(pickupSound, 0.8f);

            // Show full-screen acquire animation（显示全屏拾取展示）
            if (ItemAcquireUI.Instance != null)
                ItemAcquireUI.Instance.Show(itemToAcquire);
        }

        // Wait for acquire UI to close, then finish（等待拾取展示关闭，然后结束）
        StartCoroutine(WaitForAcquireClose());
    }

    /// <summary>
    /// Wait for ItemAcquireUI to close, then return to main scene
    /// 等待拾取展示关闭，然后返回主场景
    /// </summary>
    private IEnumerator WaitForAcquireClose()
    {
        // Wait while acquire UI is showing（等待拾取展示关闭）
        while (ItemAcquireUI.Instance != null && ItemAcquireUI.Instance.IsShowing)
            yield return null;

        // Fade to black（淡入黑屏）
        yield return StartCoroutine(Fade(0f, 1f, fadeDuration));

        // Hide closeup panel（隐藏近景面板）
        if (closeupPanel != null) closeupPanel.SetActive(false);

        // Fade back to scene（淡出黑屏，回到主场景）
        yield return StartCoroutine(Fade(1f, 0f, fadeDuration));

        // Mark as opened（标记已打开）
        hasBeenOpened = true;

        // Show post-dialogue（显示结束后的对话）
        if (!string.IsNullOrEmpty(postDialogue) && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.ShowDialogue(postDialogue);
        }

        Log("Sequence complete, cabinet locked（序列完成，柜子已锁定）");
        EndSequence(true);
    }

    // ============== Fade Transition（淡入淡出过渡）==============

    /// <summary>
    /// Fade overlay alpha from 'from' to 'to' over 'duration' seconds
    /// 在指定时间内将遮罩透明度从 from 渐变到 to
    /// </summary>
    private IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeOverlay == null) yield break;

        fadeOverlay.gameObject.SetActive(true);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Color c = fadeOverlay.color;
            c.a = Mathf.Lerp(from, to, t);
            fadeOverlay.color = c;
            yield return null;
        }

        Color final = fadeOverlay.color;
        final.a = to;
        fadeOverlay.color = final;

        // Hide overlay when fully transparent（完全透明时隐藏遮罩）
        if (to <= 0f) fadeOverlay.gameObject.SetActive(false);
    }

    // ============== End Sequence（结束序列）==============

    /// <summary>
    /// End the interaction sequence（结束互动序列）
    /// </summary>
    private void EndSequence(bool completed)
    {
        if (choicePanel != null) choicePanel.SetActive(false);
        if (closeupPanel != null) closeupPanel.SetActive(false);

        IsInSequence = false;
        sequenceStep = 0;

        if (completed) hasBeenOpened = true;

        Log(completed ? "Interaction complete, cabinet locked（互动完成，柜子锁定）" : "Interaction cancelled（互动取消）");
    }

    // ============== Trigger Events（触发器事件）==============

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            // Show hint only if not opened and not in sequence（仅在未打开且未在序列中时显示提示）
            if (hintObject != null && !hasBeenOpened && !IsInSequence)
                hintObject.SetActive(true);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (hintObject != null) hintObject.SetActive(false);
            // Cancel sequence if player walks away（玩家离开时取消序列）
            if (IsInSequence) EndSequence(false);
        }
    }

    /// <summary>
    /// Log debug message（输出调试日志）
    /// </summary>
    private void Log(string msg)
    {
        if (enableDebugLog) Debug.Log($"[LockedContainer] {msg}");
    }
}