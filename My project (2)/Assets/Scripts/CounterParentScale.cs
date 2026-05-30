using UnityEngine;

/// <summary>
/// CounterParentScale（抵消父物体缩放）
/// Keeps this transform's world scale constant regardless of parent scale
/// 让此物体的世界缩放保持恒定，不受父物体缩放影响
/// Mount on: HintRoot or any UI that should not stretch with parent
/// 挂载于：HintRoot 或任何不想跟随父物体拉伸的子物体
/// </summary>
[ExecuteAlways]  // 编辑器模式下也实时生效，方便预览
public class CounterParentScale : MonoBehaviour
{
    [Header("Target Local Scale（目标本地缩放）")]
    [Tooltip("不受父物体影响时，这个物体应该呈现的缩放值")]
    public Vector3 targetScale = new Vector3(0.01f, 0.01f, 0.01f);

    void LateUpdate()
    {
        if (transform.parent == null)
        {
            // 没有父物体，直接用 targetScale
            transform.localScale = targetScale;
            return;
        }

        // Get parent's world scale（获取父物体的世界缩放）
        Vector3 parentScale = transform.parent.lossyScale;

        // Compute compensation（计算补偿缩放）
        // localScale × parentScale = world scale
        // 所以 localScale = 想要的 world scale / parentScale
        Vector3 compensated = new Vector3(
            parentScale.x != 0 ? targetScale.x / parentScale.x : targetScale.x,
            parentScale.y != 0 ? targetScale.y / parentScale.y : targetScale.y,
            parentScale.z != 0 ? targetScale.z / parentScale.z : targetScale.z
        );

        transform.localScale = compensated;
    }
}