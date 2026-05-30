using UnityEngine;
using TMPro;
using System.Collections;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI References")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI dialogueText;
    public TextMeshProUGUI speakerNameText;
    public GameObject continueHint;

    [Header("Typewriter Settings")]
    public float typeSpeed = 0.06f;
    public float autoCloseDelay = 0f;

    [Header("Continue Hint Animation")]
    public float hintBlinkPeriod = 1.0f;
    [Range(0f, 1f)] public float hintAlphaMin = 0.3f;
    [Range(0f, 1f)] public float hintAlphaMax = 1.0f;

    [Header("Input")]
    public KeyCode advanceKey = KeyCode.Space;

    public bool IsDialogueActive { get; private set; }

    private bool isTyping = false;
    private string currentFullMessage = "";
    private Coroutine typingCoroutine;
    private Coroutine hintBlinkCoroutine;
    private TextMeshProUGUI hintTextComp;

    private DialogueLine[] currentLines;
    private int currentLineIndex = 0;
    private bool waitingForInput = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        DontDestroyOnLoad(transform.root.gameObject);

        if (dialoguePanel == null || dialogueText == null)
        {
            Debug.LogError("请在 Inspector 中拖入 dialoguePanel 和 dialogueText！");
            enabled = false;
            return;
        }

        if (continueHint != null)
        {
            hintTextComp = continueHint.GetComponent<TextMeshProUGUI>();
        }

        dialoguePanel.SetActive(false);
        if (continueHint != null) continueHint.SetActive(false);
        if (speakerNameText != null) speakerNameText.text = "";
        IsDialogueActive = false;
    }

    void Update()
    {
        if (!IsDialogueActive) return;

        if (Input.GetKeyDown(advanceKey))
        {
            if (isTyping)
            {
                FastForwardTyping();
            }
            else if (waitingForInput)
            {
                AdvanceToNext();
            }
        }
    }

    public void ShowDialogue(string message)
    {
        if (string.IsNullOrEmpty(message)) return;

        DialogueLine line = new DialogueLine
        {
            speakerName = "",
            message = message,
            typeSpeedOverride = 0f,
            pauseAfter = 0f,
            autoAdvance = false
        };
        ShowDialogueLines(new DialogueLine[] { line });
    }

    public void ShowDialogueLines(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0) return;

        StopAllCoroutines();
        typingCoroutine = null;
        hintBlinkCoroutine = null;

        currentLines = lines;
        currentLineIndex = 0;

        dialoguePanel.SetActive(true);
        IsDialogueActive = true;

        PlayCurrentLine();
    }

    public void HideDialogue()
    {
        StopAllCoroutines();
        typingCoroutine = null;
        hintBlinkCoroutine = null;

        dialogueText.text = "";
        if (speakerNameText != null) speakerNameText.text = "";
        dialoguePanel.SetActive(false);
        if (continueHint != null) continueHint.SetActive(false);

        IsDialogueActive = false;
        isTyping = false;
        waitingForInput = false;
        currentLines = null;
        currentLineIndex = 0;
    }

    private void PlayCurrentLine()
    {
        if (currentLines == null || currentLineIndex >= currentLines.Length)
        {
            HideDialogue();
            return;
        }

        DialogueLine line = currentLines[currentLineIndex];

        if (speakerNameText != null)
        {
            speakerNameText.text = string.IsNullOrEmpty(line.speakerName) ? "" : line.speakerName + "：";
        }

        if (continueHint != null) continueHint.SetActive(false);
        waitingForInput = false;

        currentFullMessage = line.message;
        float speed = line.typeSpeedOverride > 0f ? line.typeSpeedOverride : typeSpeed;

        typingCoroutine = StartCoroutine(TypeTextRoutine(line, speed));
    }

    /// <summary>
    /// Typewriter with rich-text tag support（支持富文本标签的逐字打字机）
    /// Rich text tags like <color=#cc6666> are added instantly as a whole,
    /// only visible characters are typed one by one.
    /// 富文本标签（如 <color=#cc6666>）会被整体瞬间添加，
    /// 只有可见字符才逐字显示。
    /// </summary>
    private IEnumerator TypeTextRoutine(DialogueLine line, float speed)
    {
        isTyping = true;
        dialogueText.text = "";

        string message = line.message;
        int index = 0;
        string accumulatedText = "";

        while (index < message.Length)
        {
            char currentChar = message[index];

            if (currentChar == '<')
            {
                // Found start of a rich text tag (e.g. <color=#cc6666>, </color>)
                // 找到了富文本标签的开始（如 <color=#cc6666>, </color>）
                // Find the end of the tag
                int endIndex = message.IndexOf('>', index);
                if (endIndex != -1)
                {
                    // Add the entire tag as one block（把整个标签一次性添加）
                    string tag = message.Substring(index, endIndex - index + 1);
                    accumulatedText += tag;
                    dialogueText.text = accumulatedText;
                    index = endIndex + 1;
                    continue;
                }
            }

            // Normal visible character（普通可见字符，逐字添加）
            accumulatedText += currentChar;
            dialogueText.text = accumulatedText;
            index++;

            yield return new WaitForSeconds(speed);
        }

        if (line.pauseAfter > 0f)
        {
            yield return new WaitForSeconds(line.pauseAfter);
        }

        OnLineTypingComplete(line);
    }

    private void FastForwardTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
        dialogueText.text = currentFullMessage;

        DialogueLine line = currentLines[currentLineIndex];
        OnLineTypingComplete(line);
    }

    private void OnLineTypingComplete(DialogueLine line)
    {
        isTyping = false;

        if (line.autoAdvance)
        {
            AdvanceToNext();
            return;
        }

        waitingForInput = true;

        if (continueHint != null)
        {
            continueHint.SetActive(true);
            if (hintBlinkCoroutine != null) StopCoroutine(hintBlinkCoroutine);
            hintBlinkCoroutine = StartCoroutine(BlinkHintRoutine());
        }

        bool isLastLine = (currentLineIndex >= currentLines.Length - 1);
        if (isLastLine && autoCloseDelay > 0f)
        {
            StartCoroutine(AutoCloseRoutine());
        }
    }

    private void AdvanceToNext()
    {
        currentLineIndex++;

        if (currentLineIndex >= currentLines.Length)
        {
            HideDialogue();
        }
        else
        {
            PlayCurrentLine();
        }
    }

    private IEnumerator AutoCloseRoutine()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        if (IsDialogueActive && !isTyping && waitingForInput)
        {
            HideDialogue();
        }
    }

    private IEnumerator BlinkHintRoutine()
    {
        if (hintTextComp == null) yield break;

        float t = 0f;
        while (true)
        {
            t += Time.unscaledDeltaTime;
            float phase = (Mathf.Sin(t * Mathf.PI * 2f / hintBlinkPeriod) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(hintAlphaMin, hintAlphaMax, phase);

            Color c = hintTextComp.color;
            c.a = alpha;
            hintTextComp.color = c;

            yield return null;
        }
    }
}