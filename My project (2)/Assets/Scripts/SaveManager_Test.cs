using UnityEngine;
using UnityEngine.UI;

public class SaveManager_Test : MonoBehaviour
{
    public GameObject saveLoadPanel;

    void Awake()
    {
        if (saveLoadPanel != null)
        {
            saveLoadPanel.SetActive(false);
            Debug.Log("[Test] 初始化为隐藏");
        }
        else
        {
            Debug.LogError("[Test] saveLoadPanel 字段为 null！");
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            Debug.Log("[Test] F5 按下");
            if (saveLoadPanel != null)
            {
                saveLoadPanel.SetActive(true);
                saveLoadPanel.transform.SetAsLastSibling();
                Debug.Log($"[Test] SetActive(true) 调用后，activeSelf = {saveLoadPanel.activeSelf}");
                Debug.Log($"[Test] activeInHierarchy = {saveLoadPanel.activeInHierarchy}");
            }
        }

        if (Input.GetKeyDown(KeyCode.F6))
        {
            if (saveLoadPanel != null)
            {
                saveLoadPanel.SetActive(false);
                Debug.Log("[Test] F6 关闭面板");
            }
        }
    }
}