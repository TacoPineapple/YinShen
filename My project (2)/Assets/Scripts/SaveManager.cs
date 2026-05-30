using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.IO;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("UI References（UI 引用）")]
    public GameObject saveLoadPanel;
    public TextMeshProUGUI panelTitle;
    public Button slotButton1;
    public Button slotButton2;
    public Button slotButton3;
    public Button closeButton;

    [Header("Slot Display（存档位显示）")]
    public TextMeshProUGUI slotText1;
    public TextMeshProUGUI slotText2;
    public TextMeshProUGUI slotText3;

    [Header("Settings（设置）")]
    public string saveDirectory = "/saves/";

    private bool isSaveMode = true;
    private bool isPanelOpen = false;
    private const int SLOT_COUNT = 3;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (saveLoadPanel != null) saveLoadPanel.SetActive(false);
    }

    void Start()
    {
        if (slotButton1 != null) slotButton1.onClick.AddListener(() => OnSlotClicked(0));
        if (slotButton2 != null) slotButton2.onClick.AddListener(() => OnSlotClicked(1));
        if (slotButton3 != null) slotButton3.onClick.AddListener(() => OnSlotClicked(2));
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);

        string dir = Application.persistentDataPath + saveDirectory;
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
    }

    void Update()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return;
        if (LockedContainer.IsInSequence) return;
        if (ItemAcquireUI.IsAcquiring) return;

        if (Input.GetKeyDown(KeyCode.F5)) OpenPanel(true);
        if (Input.GetKeyDown(KeyCode.F9)) OpenPanel(false);
    }

    public void OpenPanel(bool saveMode)
    {
        if (isPanelOpen) return;
        isPanelOpen = true;
        isSaveMode = saveMode;

        if (saveLoadPanel != null)
        {
            saveLoadPanel.SetActive(true);
            // ⭐ 把面板移到 Canvas 最上层，避免被其他面板挡住
            saveLoadPanel.transform.SetAsLastSibling();
        }

        if (panelTitle != null)
        {
            panelTitle.text = saveMode ? "存档" : "读档";
        }

        RefreshSlotDisplay();
    }

    public void ClosePanel()
    {
        isPanelOpen = false;
        if (saveLoadPanel != null) saveLoadPanel.SetActive(false);
    }

    private void RefreshSlotDisplay()
    {
        for (int i = 0; i < SLOT_COUNT; i++)
        {
            string slotPath = GetSlotPath(i);
            string displayText = $"存档位 {i + 1}";

            if (File.Exists(slotPath))
            {
                string json = File.ReadAllText(slotPath);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data != null && !string.IsNullOrEmpty(data.saveTime))
                {
                    displayText += $"  —  {data.saveTime}";
                    if (!string.IsNullOrEmpty(data.sceneName))
                        displayText += $"  ({data.sceneName})";
                }
                else
                {
                    displayText += "  —  （存档损坏）";
                }
            }
            else
            {
                displayText += "  —  （空）";
            }

            SetSlotText(i, displayText);
        }
    }

    private void SetSlotText(int index, string text)
    {
        TextMeshProUGUI target = null;
        switch (index)
        {
            case 0: target = slotText1; break;
            case 1: target = slotText2; break;
            case 2: target = slotText3; break;
        }
        if (target != null) target.text = text;
    }

    private void OnSlotClicked(int slotIndex)
    {
        if (isSaveMode) SaveGame(slotIndex);
        else LoadGame(slotIndex);
    }

    // ============================================================
    // SAVE
    // ============================================================

    public void SaveGame(int slotIndex)
    {
        SaveData data = new SaveData();
        data.sceneName = SceneManager.GetActiveScene().name;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            data.playerPosX = player.transform.position.x;
            data.playerPosY = player.transform.position.y;
        }

        if (InventoryManager.Instance != null)
        {
            foreach (Item item in InventoryManager.Instance.Items)
            {
                if (!string.IsNullOrEmpty(item.itemId))
                    data.itemIds.Add(item.itemId);
            }
        }

        LockedContainer[] containers = FindObjectsOfType<LockedContainer>(true);
        foreach (LockedContainer container in containers)
        {
            data.containerStates.Add(new ContainerSaveState
            {
                containerName = container.gameObject.name,
                hasBeenOpened = container.HasBeenOpened
            });
        }

        string json = JsonUtility.ToJson(data, true);
        string path = GetSlotPath(slotIndex);
        File.WriteAllText(path, json);

        if (DialogueManager.Instance != null)
            DialogueManager.Instance.ShowDialogue("游戏已保存。");

        RefreshSlotDisplay();
        ClosePanel();
    }

    // ============================================================
    // LOAD
    // ============================================================

    public void LoadGame(int slotIndex)
    {
        string path = GetSlotPath(slotIndex);
        if (!File.Exists(path))
        {
            if (DialogueManager.Instance != null)
                DialogueManager.Instance.ShowDialogue("这个存档位是空的。");
            return;
        }

        string json = File.ReadAllText(path);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        if (data == null || string.IsNullOrEmpty(data.sceneName)) return;

        _pendingLoadData = data;
        _pendingLoadSlot = slotIndex;

        ClosePanel();

        if (SceneFader.Instance != null)
        {
            SceneFader.Instance.FadeOut(0.5f, () =>
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                SceneManager.LoadScene(data.sceneName);
            });
        }
        else
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.LoadScene(data.sceneName);
        }
    }

    private SaveData _pendingLoadData = null;
    private int _pendingLoadSlot = -1;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (_pendingLoadData == null) return;

        SaveData data = _pendingLoadData;
        _pendingLoadData = null;

        StartCoroutine(RestorePlayerPosition(data));
        RestoreInventory(data);
        RestoreContainerStates(data);

        if (SceneFader.Instance != null)
            SceneFader.Instance.FadeIn(0.5f);
    }

    private System.Collections.IEnumerator RestorePlayerPosition(SaveData data)
    {
        yield return null;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = new Vector2(data.playerPosX, data.playerPosY);
                rb.velocity = Vector2.zero;
            }
            else
            {
                player.transform.position = new Vector3(data.playerPosX, data.playerPosY, 0);
            }
            if (CameraFollow.Instance != null)
                CameraFollow.Instance.SnapToTarget();
        }
    }

    private void RestoreInventory(SaveData data)
    {
        if (InventoryManager.Instance == null) return;
        InventoryManager.Instance.Clear();

        foreach (string itemId in data.itemIds)
        {
            Item foundItem = FindItemById(itemId);
            if (foundItem != null)
                InventoryManager.Instance.AddItem(foundItem);
            else
            {
                Item fallback = new Item
                {
                    itemId = itemId,
                    itemName = itemId,
                    detailDescription = "（存档恢复的物品）"
                };
                InventoryManager.Instance.AddItem(fallback);
            }
        }
    }

    private Item FindItemById(string itemId)
    {
        PickupItem[] pickups = FindObjectsOfType<PickupItem>(true);
        foreach (PickupItem p in pickups)
        {
            if (p.itemData != null && p.itemData.itemId == itemId)
                return p.itemData;
        }

        LockedContainer[] containers = FindObjectsOfType<LockedContainer>(true);
        foreach (LockedContainer c in containers)
        {
            if (c.itemToAcquire != null && c.itemToAcquire.itemId == itemId)
                return c.itemToAcquire;
        }

        return null;
    }

    private void RestoreContainerStates(SaveData data)
    {
        LockedContainer[] containers = FindObjectsOfType<LockedContainer>(true);
        foreach (LockedContainer container in containers)
        {
            string name = container.gameObject.name;
            ContainerSaveState state = data.containerStates.Find(s => s.containerName == name);
            if (state != null)
                container.SetOpenedState(state.hasBeenOpened);
        }
    }

    private string GetSlotPath(int slotIndex)
    {
        return Application.persistentDataPath + saveDirectory + "save_" + slotIndex + ".json";
    }

    public bool HasSaveData(int slotIndex)
    {
        return File.Exists(GetSlotPath(slotIndex));
    }
}