using UnityEngine;

[System.Serializable]
public class Item
{
    [Header("Basic Info（基本信息）")]
    public string itemId = "";
    public string itemName = "";
    public Sprite icon;

    [Header("Description（描述）")]
    public string pickupMessage = "获得了 xxxx";
    [TextArea(2, 6)]
    public string detailDescription = "这是一件物品……";

    [Header("Item Behavior（物品行为）")]
    [Tooltip("是否为消耗品（使用后从背包消失）")]
    public bool isConsumable = false;

    [Header("Sound Effects（音效）")]
    public AudioClip specificPickupSound;
}