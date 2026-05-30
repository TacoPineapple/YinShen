using UnityEngine;

/// <summary>
/// PickupItem（可拾取物品）
/// Features（功能）:
///   - Press E to pick up（按 E 拾取）
///   - White outline on hover（靠近时白色描边）
///   - Full-screen acquire animation（全屏拾取展示）
///   - Generic + specific pickup sounds（通用 + 专属音效）
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PickupItem : MonoBehaviour
{
    [Header("Item Data（物品数据）")]
    public Item itemData;

    [Header("Optional: Hint UI（可选：提示 UI）")]
    public GameObject hintObject;

    [Header("Outline Effect（描边效果）")]
    [Tooltip("靠近时是否显示白色描边")]
    public bool showOutline = true;

    [Tooltip("描边宽度（相对于原图的缩放比例，1.05 = 5% 宽出）")]
    public float outlineScale = 1.08f;

    [Tooltip("描边透明度（0~1）")]
    [Range(0f, 1f)]
    public float outlineOpacity = 0.6f;

    [Header("Sound Effects（音效）")]
    public AudioClip genericPickupSound;
    [Range(0f, 1f)] public float genericSoundVolume = 0.7f;

    [Header("Behavior（行为）")]
    public bool destroyOnPickup = true;
    public float destroyDelay = 0.5f;

    // Private state
    private bool playerInRange = false;
    private bool hasBeenPickedUp = false;

    // Outline object（描边物体）
    private GameObject outlineObject;
    private SpriteRenderer outlineRenderer;
    private SpriteRenderer mainRenderer;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (!col.isTrigger) col.isTrigger = true;

        if (hintObject != null) hintObject.SetActive(false);

        if (itemData == null)
        {
            Debug.LogError($"[PickupItem] {name} 的 itemData 未设置！");
        }

        // Get the main SpriteRenderer（获取主 SpriteRenderer）
        mainRenderer = GetComponent<SpriteRenderer>();

        // Create outline object（创建描边物体）
        if (showOutline && mainRenderer != null && mainRenderer.sprite != null)
        {
            CreateOutline();
        }
    }

    /// <summary>
    /// Create the white outline sprite（创建白色描边精灵）
    /// Placed behind the main sprite with a slightly larger scale
    /// 放在主精灵后面，略大一点，白色半透明
    /// </summary>
    private void CreateOutline()
    {
        outlineObject = new GameObject($"{name}_Outline");
        outlineObject.transform.SetParent(transform, false);

        // Copy SpriteRenderer settings（复制主精灵的设置）
        outlineRenderer = outlineObject.AddComponent<SpriteRenderer>();
        outlineRenderer.sprite = mainRenderer.sprite;
        outlineRenderer.color = new Color(1f, 1f, 1f, 0f);  // 初始透明
        outlineRenderer.sortingLayerID = mainRenderer.sortingLayerID;
        outlineRenderer.sortingOrder = mainRenderer.sortingOrder - 1;  // 放在主图后面

        // Slightly larger scale（略大一点，形成描边效果）
        outlineObject.transform.localScale = Vector3.one * outlineScale;

        // Hide by default（默认隐藏）
        outlineObject.SetActive(false);
    }

    void Update()
    {
        if (playerInRange && Input.GetKeyDown(KeyCode.E) && !hasBeenPickedUp && itemData != null)
        {
            hasBeenPickedUp = true;

            bool added = InventoryManager.Instance != null && InventoryManager.Instance.AddItem(itemData);

            if (added)
            {
                PlayPickupSounds();

                if (ItemAcquireUI.Instance != null)
                {
                    ItemAcquireUI.Instance.Show(itemData);
                }

                InventoryUI invUI = FindObjectOfType<InventoryUI>();
                if (invUI != null) invUI.Refresh();

                if (destroyOnPickup)
                {
                    SpriteRenderer sr = GetComponent<SpriteRenderer>();
                    if (sr != null) sr.enabled = false;
                    if (hintObject != null) hintObject.SetActive(false);

                    // Hide outline too（描边也隐藏）
                    if (outlineObject != null) outlineObject.SetActive(false);

                    Collider2D col = GetComponent<Collider2D>();
                    if (col != null) col.enabled = false;

                    Destroy(gameObject, destroyDelay);
                }
            }
            else
            {
                hasBeenPickedUp = false;
                Debug.LogWarning("[PickupItem] 物品添加失败，可能已拥有或背包已满");
            }
        }

        // ⭐ Outline fade effect（玩家在范围内时显示描边，否则隐藏）
        if (outlineObject != null && outlineRenderer != null)
        {
            if (playerInRange && !hasBeenPickedUp)
            {
                outlineObject.SetActive(true);
                // Smooth fade in（淡入）
                Color c = outlineRenderer.color;
                c.a = Mathf.Lerp(c.a, outlineOpacity, Time.deltaTime * 10f);
                outlineRenderer.color = c;
            }
            else
            {
                // Smooth fade out（淡出）
                Color c = outlineRenderer.color;
                c.a = Mathf.Lerp(c.a, 0f, Time.deltaTime * 10f);
                outlineRenderer.color = c;
                if (c.a < 0.01f) outlineObject.SetActive(false);
            }
        }
    }

    private void PlayPickupSounds()
    {
        if (AmbientPlayer.Instance == null) return;

        if (genericPickupSound != null)
        {
            AmbientPlayer.Instance.PlaySFX(genericPickupSound, genericSoundVolume);
        }

        if (itemData != null && itemData.specificPickupSound != null)
        {
            AmbientPlayer.Instance.PlaySFX(itemData.specificPickupSound, 1f);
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