using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// InventoryManager（背包管理器）
/// Singleton that manages items the player has collected
/// 单例，管理玩家已收集的全部物品
/// Cross-scene persistent via DontDestroyOnLoad
/// 跨场景保留
/// Mount on（挂载于）: Canvas（或其他常驻物体）
/// </summary>
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Inventory Settings（背包设置）")]
    [Tooltip("背包最大容量")]
    public int maxSlots = 20;

    // The actual item list（实际物品列表）
    private List<Item> items = new List<Item>();

    // Public read-only access to items（公开只读访问）
    public IReadOnlyList<Item> Items => items.AsReadOnly();

    void Awake()
    {
        // Singleton guard（单例守卫）
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Persist across scenes（跨场景保留）
        DontDestroyOnLoad(transform.root.gameObject);
    }

    /// <summary>
    /// Add an item to the inventory
    /// 向背包添加一个物品
    /// </summary>
    /// <returns>true if added successfully（成功添加返回 true）</returns>
    public bool AddItem(Item item)
    {
        if (item == null) return false;

        if (items.Count >= maxSlots)
        {
            Debug.LogWarning($"[Inventory] 背包已满！无法添加 {item.itemName}");
            return false;
        }

        // Check for duplicates by itemId（按 ID 检查是否已存在）
        if (HasItem(item.itemId))
        {
            Debug.Log($"[Inventory] 已拥有物品 {item.itemName}，跳过添加");
            return false;
        }

        items.Add(item);
        Debug.Log($"[Inventory] 添加物品：{item.itemName}（ID: {item.itemId}），当前共 {items.Count} 件");
        return true;
    }

    /// <summary>
    /// Remove an item by ID（按 ID 移除物品）
    /// </summary>
    public bool RemoveItem(string itemId)
    {
        Item found = items.Find(i => i.itemId == itemId);
        if (found != null)
        {
            items.Remove(found);
            Debug.Log($"[Inventory] 移除物品：{found.itemName}（ID: {itemId}）");
            return true;
        }
        return false;
    }

    /// <summary>
    /// Check if an item exists in inventory（检查是否有某物品）
    /// </summary>
    public bool HasItem(string itemId)
    {
        return items.Exists(i => i.itemId == itemId);
    }

    /// <summary>
    /// Get an item by ID（按 ID 获取物品）
    /// </summary>
    public Item GetItem(string itemId)
    {
        return items.Find(i => i.itemId == itemId);
    }

    /// <summary>
    /// Get all item IDs（获取所有物品 ID 列表，用于存档）
    /// </summary>
    public string[] GetAllItemIds()
    {
        return items.ConvertAll(i => i.itemId).ToArray();
    }

    /// <summary>
    /// Clear all items（清空背包，用于新游戏）
    /// </summary>
    public void Clear()
    {
        items.Clear();
        Debug.Log("[Inventory] 背包已清空");
    }
}