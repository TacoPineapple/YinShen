using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemAcquireUI : MonoBehaviour
{
    public static ItemAcquireUI Instance { get; private set; }

    // ⭐ 新增：全局标志，PlayerController 会检查这个
    public static bool IsAcquiring { get; private set; }

    [Header("UI References（UI 引用，必填）")]
    public GameObject acquirePanel;
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public Image backgroundImage;

    [Header("Animation Settings")]
    public float fadeDuration = 0.3f;

    public bool IsShowing { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (acquirePanel != null) acquirePanel.SetActive(false);
        IsShowing = false;
        IsAcquiring = false;
    }

    void Start()
    {
        if (backgroundImage != null)
        {
            Button bgBtn = backgroundImage.gameObject.GetComponent<Button>();
            if (bgBtn == null) bgBtn = backgroundImage.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.RemoveAllListeners();
            bgBtn.onClick.AddListener(OnClickBackground);
        }
    }

    void Update()
    {
        if (IsShowing)
        {
            if (Input.GetKeyDown(KeyCode.Space) ||
                Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.Escape))
            {
                Hide();
            }
        }
    }

    public void Show(Item item)
    {
        if (item == null) return;
        if (acquirePanel == null) return;

        // 设置图标
        if (iconImage != null)
        {
            if (item.icon != null)
            {
                iconImage.sprite = item.icon;
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                // ⭐ 没有图标就隐藏图标区域（只显示文字）
                iconImage.gameObject.SetActive(false);
            }
        }

        // 设置名称
        if (nameText != null)
        {
            nameText.text = item.itemName;
        }

        // 显示面板
        acquirePanel.SetActive(true);
        IsShowing = true;

        // ⭐ 冻结玩家输入
        IsAcquiring = true;
    }

    public void Hide()
    {
        IsShowing = false;
        // ⭐ 解冻玩家输入
        IsAcquiring = false;
        if (acquirePanel != null) acquirePanel.SetActive(false);
    }

    public void OnClickBackground()
    {
        if (IsShowing) Hide();
    }
}