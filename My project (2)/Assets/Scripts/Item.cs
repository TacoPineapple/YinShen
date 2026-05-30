using UnityEngine;

/// <summary>
/// Item（物品数据）
/// Represents a single item in the game（游戏中单个物品的数据）
/// </summary>
[System.Serializable]
public class Item
{
    [Header("Basic Info（基本信息）")]
    [Tooltip("物品唯一 ID（用于存档和触发逻辑，如 key_old_cabinet）")]
    public string itemId = "";

    [Tooltip("物品名称（显示在背包里，如「旧钥匙」「泛黄的信」）")]
    public string itemName = "";

    [Tooltip("物品图标（Sprite），可留空")]
    public Sprite icon;

    [Header("Description（描述）")]
    [Tooltip("拾取时显示的提示文字")]
    public string pickupMessage = "获得了 xxxx";

    [Tooltip("在背包里点击查看时显示的详细描述")]
    [TextArea(2, 6)]
    public string detailDescription = "这是一件物品……";

    [Header("Sound Effects（音效）")]
    [Tooltip("专属拾取音效（可留空，留空则只播放通用音效）")]
    public AudioClip specificPickupSound;
}