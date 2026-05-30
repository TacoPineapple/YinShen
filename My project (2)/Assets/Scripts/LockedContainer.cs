using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// LockedContainer（带锁容器 + 多阶段近景互动）
/// Supports: multiple closeup sprites, per-step sounds, post-pickup dialogue
/// 支持多张近景图片、每步音效、拾取后对话
/// </summary>
public class LockedContainer : MonoBehaviour
{
    [Header("Required Item（需要的物品ID）")]
    [Tooltip("玩家必须有此物品才能进入开锁流程")]
    public string requiredItemId = "key_old_cabinet";

    [Tooltip("使用后是否消耗该物品（从背包消失）")]
    public bool consumeRequiredItem = true;

    [Header("Hint UI（靠近提示）")]
    public GameObject hintObject;

    [Header("No-Key Dialogue（没钥匙时的多句对话）")]
    public DialogueLine[] investigationDialogueLines;

    [Header("No-Key Sound（没钥匙时的互动音效）")]
    public AudioClip investigationSound;

    [Header("Choice Panel（选项面板）")]
    public GameObject choicePanel;
    public Button buttonOpen;
    public Button buttonStay;
    public string buttonOpenText = "尝试打开";
    public string buttonStayText = "还有别的事要做";
    public string choiceDialogueText = "刚刚捡到的钥匙，要试试能不能打开吗？";

    [Header("Unlock Sound（开锁音效 - 点击尝试打开时播放）")]
    public AudioClip unlockSound;

    [Header("Closeup Sprites（近景图片组）")]
    public GameObject closeupPanel;
    public Image closeupImage;
    public Sprite closedSprite;
    public Sprite openSprite;
    public Sprite afterPickupSprite;

    [Header("Clickable Areas（可点击区域）")]
    public Button drawerButton;
    public Button envelopeButton;
    public GameObject envelopeButtonObj;

    [Header("Item to Acquire（拾取的物品）")]
    public Item itemToAcquire;

    [Header("Transition Overlay（过渡遮罩）")]
    public Image fadeOverlay;
    public float fadeDuration = 0.5f;

    [Header("Post-Pickup Dialogue（拾取后对话）")]
    [TextArea]
    public string afterPickupDialogue = "一封被撕开过的信封，上面写着魏向阳收";

    [Header("Post-Dialogue（完全结束后对话）")]
    [TextArea]
    public string postDialogue = "这封信是林叔送来的，在给他看看好了";

    [Header("Audio（音效）")]
    public AudioClip openSound;
    public AudioClip pickupSound;

    [Header("Debug（调试）")]
    public bool enableDebugLog = true;

    public static bool IsInSequence { get; private set; }

    // ⭐ 公开属性：供 SaveManager 读取状态
    public bool HasBeenOpened => hasBeenOpened;

    private bool playerInRange = false;
    private bool hasBeenOpened = false;
    private int sequenceStep = 0;
    private bool waitingForInvestigationEnd = false;
    private bool waitingForChoiceDialogueEnd = false;

    void Awake()
    {
        if (hintObject != null) hintObject.SetActive(false);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (closeupPanel != null) closeupPanel.SetActive(false);
        if (envelopeButtonObj != null) envelopeButtonObj.SetActive(false);
        if (fadeOverlay != null) fadeOverlay.color = new Color(0, 0, 0, 0);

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

        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger) col.isTrigger = true;
    }

    void Update()
    {
        if (!playerInRange || hasBeenOpened) return;

        if (waitingForInvestigationEnd)
        {
            if (DialogueManager.Instance == null || !DialogueManager.Instance.IsDialogueActive)
            {
                waitingForInvestigationEnd = false;
                IsInSequence = false;
            }
            return;
        }

        if (waitingForChoiceDialogueEnd)
        {
            if (DialogueManager.Instance == null || !DialogueManager.Instance.IsDialogueActive)
            {
                waitingForChoiceDialogueEnd = false;
                if (choicePanel != null) choicePanel.SetActive(true);
            }
            return;
        }

        if (IsInSequence) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            bool hasKey = InventoryManager.Instance != null && InventoryManager.Instance.HasItem(requiredItemId);
            if (hasKey) ShowChoiceDialogue();
            else ShowInvestigationDialogue();
        }
    }

    private void ShowInvestigationDialogue()
    {
        if (DialogueManager.Instance == null) return;
        Log("没钥匙，显示调查对话");

        if (investigationSound != null && AmbientPlayer.Instance != null)
            AmbientPlayer.Instance.PlaySFX(investigationSound, 0.8f);

        IsInSequence = true;
        if (investigationDialogueLines != null && investigationDialogueLines.Length > 0)
            DialogueManager.Instance.ShowDialogueLines(investigationDialogueLines);
        else
            DialogueManager.Instance.ShowDialogue("柜门紧锁着。");
        waitingForInvestigationEnd = true;
    }

    private void ShowChoiceDialogue()
    {
        if (DialogueManager.Instance == null) return;
        Log("有钥匙，显示选项对话");

        IsInSequence = true;
        if (hintObject != null) hintObject.SetActive(false);

        DialogueManager.Instance.ShowDialogue(choiceDialogueText);
        waitingForChoiceDialogueEnd = true;
    }

    private void OnOpenClicked()
    {
        Log("选择：尝试打开");

        if (unlockSound != null && AmbientPlayer.Instance != null)
            AmbientPlayer.Instance.PlaySFX(unlockSound, 0.8f);

        // 消耗钥匙（如果设为消耗品）
        if (consumeRequiredItem && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.RemoveItem(requiredItemId);
            Log($"已消耗物品：{requiredItemId}");
        }

        if (choicePanel != null) choicePanel.SetActive(false);
        StartCoroutine(FadeToCloseup());
    }

    private void OnStayClicked()
    {
        Log("选择：还有别的事要做");
        EndSequence(false);
    }

    // ============== 近景流程 ==============

    private IEnumerator FadeToCloseup()
    {
        yield return StartCoroutine(Fade(0f, 1f, fadeDuration));

        if (closeupPanel != null) closeupPanel.SetActive(true);
        if (closeupImage != null && closedSprite != null) closeupImage.sprite = closedSprite;
        if (envelopeButtonObj != null) envelopeButtonObj.SetActive(false);

        yield return StartCoroutine(Fade(1f, 0f, fadeDuration));

        sequenceStep = 2;
        Log("近景画面1：等待点击抽屉");
    }

    private void OnDrawerClicked()
    {
        if (sequenceStep != 2) return;
        Log("点击抽屉，切换到画面2");

        if (openSound != null && AmbientPlayer.Instance != null)
            AmbientPlayer.Instance.PlaySFX(openSound, 0.8f);

        if (closeupImage != null && openSprite != null)
            closeupImage.sprite = openSprite;

        if (envelopeButtonObj != null) envelopeButtonObj.SetActive(true);

        sequenceStep = 3;
    }

    private void OnEnvelopeClicked()
    {
        if (sequenceStep != 3) return;
        Log("点击信封，开始拾取流程");

        sequenceStep = 4;
        if (envelopeButtonObj != null) envelopeButtonObj.SetActive(false);

        if (itemToAcquire != null && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.AddItem(itemToAcquire);

            if (itemToAcquire.specificPickupSound != null && AmbientPlayer.Instance != null)
            {
                AmbientPlayer.Instance.PlaySFX(itemToAcquire.specificPickupSound, 1f);
            }
            else if (pickupSound != null && AmbientPlayer.Instance != null)
            {
                AmbientPlayer.Instance.PlaySFX(pickupSound, 0.8f);
            }

            if (ItemAcquireUI.Instance != null)
            {
                ItemAcquireUI.Instance.Show(itemToAcquire);
            }
        }

        StartCoroutine(AfterPickupRoutine());
    }

    private IEnumerator AfterPickupRoutine()
    {
        if (ItemAcquireUI.Instance != null)
        {
            while (ItemAcquireUI.Instance.IsShowing)
                yield return null;
        }

        if (closeupImage != null && afterPickupSprite != null)
            closeupImage.sprite = afterPickupSprite;

        if (!string.IsNullOrEmpty(afterPickupDialogue) && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.ShowDialogue(afterPickupDialogue);
            while (DialogueManager.Instance.IsDialogueActive)
                yield return null;
        }

        yield return StartCoroutine(Fade(0f, 1f, fadeDuration));
        if (closeupPanel != null) closeupPanel.SetActive(false);
        yield return StartCoroutine(Fade(1f, 0f, fadeDuration));

        hasBeenOpened = true;
        if (!string.IsNullOrEmpty(postDialogue) && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.ShowDialogue(postDialogue);
            while (DialogueManager.Instance.IsDialogueActive)
                yield return null;
        }

        Log("全部流程完成，柜子已锁定");
        EndSequence(true);
    }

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

        if (to <= 0f) fadeOverlay.gameObject.SetActive(false);
    }

    private void EndSequence(bool completed)
    {
        if (choicePanel != null) choicePanel.SetActive(false);
        if (closeupPanel != null) closeupPanel.SetActive(false);

        IsInSequence = false;
        waitingForInvestigationEnd = false;
        waitingForChoiceDialogueEnd = false;
        sequenceStep = 0;

        if (completed) hasBeenOpened = true;

        Log(completed ? "互动完成，柜子锁定" : "互动取消");
    }

    // ⭐ 公开方法：供 SaveManager 从存档恢复状态
    public void SetOpenedState(bool opened)
    {
        hasBeenOpened = opened;
        if (opened)
        {
            if (hintObject != null) hintObject.SetActive(false);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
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
            if (IsInSequence) EndSequence(false);
        }
    }

    private void Log(string msg) { if (enableDebugLog) Debug.Log($"[LockedContainer] {msg}"); }
    private void LogWarning(string msg) { if (enableDebugLog) Debug.LogWarning($"[LockedContainer] {msg}"); }
    private void LogError(string msg) { Debug.LogError($"[LockedContainer] {msg}"); }
}