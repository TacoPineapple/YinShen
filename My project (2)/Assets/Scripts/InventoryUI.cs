using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class InventoryUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject inventoryPanel;
    public Transform gridContainer;
    public GameObject detailPanel;
    public TextMeshProUGUI detailText;
    public GameObject emptyHint;
    public Image backgroundImage;

    [Header("Slot Appearance（格子外观）")]
    [Tooltip("格子的背景图片（道具框），留空则使用纯色")]
    public Sprite slotBackgroundSprite;

    [Tooltip("格子背景颜色（如果没设置背景图片，则使用此颜色）")]
    public Color slotBackgroundColor = new Color(80, 60, 50, 200);

    [Header("Font Settings")]
    public TMP_FontAsset itemNameFont;

    [Header("Settings")]
    public KeyCode toggleKey = KeyCode.Tab;
    public Vector2 slotSize = new Vector2(160, 200);
    public float iconSize = 80f;

    [Header("Selection Effect")]
    public float selectScale = 1.15f;
    public float scaleDuration = 0.2f;

    public bool IsOpen { get; private set; }
    private List<GameObject> slotObjects = new List<GameObject>();
    private GameObject currentSelectedSlot = null;

    void Start()
    {
        if (inventoryPanel != null) inventoryPanel.SetActive(false);
        if (detailPanel != null) detailPanel.SetActive(false);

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
        if (Input.GetKeyDown(toggleKey))
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return;
            ToggleInventory();
        }
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseInventory();
        }
    }

    public void ToggleInventory()
    {
        IsOpen = !IsOpen;
        if (IsOpen) OpenInventory();
        else CloseInventory();
    }

    public void OpenInventory()
    {
        IsOpen = true;
        if (inventoryPanel != null) inventoryPanel.SetActive(true);
        DeselectCurrentSlot();
        if (detailPanel != null) detailPanel.SetActive(false);
        if (detailText != null) detailText.text = "";
        RefreshGrid();
    }

    public void CloseInventory()
    {
        IsOpen = false;
        DeselectCurrentSlot();
        if (inventoryPanel != null) inventoryPanel.SetActive(false);
        if (detailPanel != null) detailPanel.SetActive(false);
        if (detailText != null) detailText.text = "";
    }

    public void OnClickBackground()
    {
        DeselectCurrentSlot();
        if (detailPanel != null) detailPanel.SetActive(false);
        if (detailText != null) detailText.text = "";
    }

    private void RefreshGrid()
    {
        foreach (GameObject slot in slotObjects)
            Destroy(slot);
        slotObjects.Clear();
        currentSelectedSlot = null;

        if (InventoryManager.Instance == null) return;

        var items = InventoryManager.Instance.Items;

        if (emptyHint != null)
            emptyHint.SetActive(items.Count == 0);

        foreach (Item item in items)
            CreateItemSlot(item);
    }

    private void CreateItemSlot(Item item)
    {
        if (gridContainer == null) return;

        GameObject slot = new GameObject($"Slot_{item.itemName}");
        slot.transform.SetParent(gridContainer, false);
        RectTransform slotRt = slot.AddComponent<RectTransform>();
        slotRt.sizeDelta = new Vector2(slotSize.x, slotSize.y);

        // 格子背景
        Image bg = slot.AddComponent<Image>();
        if (slotBackgroundSprite != null)
        {
            bg.sprite = slotBackgroundSprite;
            bg.color = Color.white;
            bg.type = Image.Type.Simple;
            bg.preserveAspect = true;
        }
        else
        {
            bg.color = slotBackgroundColor;
        }

        // 图标居中
        if (item.icon != null)
        {
            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(slot.transform, false);
            RectTransform iconRt = iconObj.AddComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);
            iconRt.anchoredPosition = new Vector2(0, 0);
            Image iconImage = iconObj.AddComponent<Image>();
            iconImage.sprite = item.icon;
            iconImage.preserveAspect = true;
        }

        // ⭐ 物品名称：一行显示，不换行
        GameObject nameObj = new GameObject("Name");
        nameObj.transform.SetParent(slot.transform, false);
        RectTransform nameRt = nameObj.AddComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0.5f, 0f);
        nameRt.anchorMax = new Vector2(0.5f, 0f);
        nameRt.pivot = new Vector2(0.5f, 1f);
        nameRt.anchoredPosition = new Vector2(0, -20f);
        nameRt.sizeDelta = new Vector2(180, 35);  // ⭐ 加宽到 180，防止换行

        TextMeshProUGUI nameText = nameObj.AddComponent<TextMeshProUGUI>();
        nameText.text = item.itemName;
        nameText.fontSize = 28;  // ⭐ 稍微缩小字号（28），确保一行
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.color = new Color(230, 200, 150);

        // ⭐ 关键：强制单行显示，关闭自动换行
        nameText.enableWordWrapping = false;

        if (itemNameFont != null) nameText.font = itemNameFont;

        Button btn = slot.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(130, 90, 70);
        if (slotBackgroundSprite != null)
        {
            colors.highlightedColor = new Color(255, 255, 255, 40);
        }
        colors.normalColor = Color.white;
        btn.colors = colors;

        Item capturedItem = item;
        btn.onClick.AddListener(() => OnItemClicked(capturedItem, slot));

        slotObjects.Add(slot);
    }

    private void OnItemClicked(Item item, GameObject slot)
    {
        if (item == null) return;

        if (currentSelectedSlot == slot)
        {
            DeselectCurrentSlot();
            if (detailPanel != null) detailPanel.SetActive(false);
            if (detailText != null) detailText.text = "";
            return;
        }

        DeselectCurrentSlot();

        currentSelectedSlot = slot;
        if (slot != null)
        {
            StopCoroutine("ScaleSlot");
            StartCoroutine(ScaleSlot(slot, selectScale));
        }

        if (detailPanel != null) detailPanel.SetActive(true);
        if (detailText != null)
        {
            // ⭐ 使用 C# 转义字符 \n 才是真正换行，不是字母 n
            detailText.text = $"<b>{item.itemName}</b>\n\n{item.detailDescription}";
        }
    }

    private void DeselectCurrentSlot()
    {
        if (currentSelectedSlot != null)
        {
            StopCoroutine("ScaleSlot");
            StartCoroutine(ScaleSlot(currentSelectedSlot, 1f));
            currentSelectedSlot = null;
        }
    }

    private IEnumerator ScaleSlot(GameObject slot, float targetScale)
    {
        if (slot == null) yield break;

        Vector3 from = slot.transform.localScale;
        Vector3 to = Vector3.one * targetScale;
        float elapsed = 0f;

        while (elapsed < scaleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / scaleDuration);
            t = t * t * (3f - 2f * t);
            slot.transform.localScale = Vector3.Lerp(from, to, t);
            yield return null;
        }
        slot.transform.localScale = to;
    }

    public void Refresh()
    {
        if (IsOpen) RefreshGrid();
    }
}