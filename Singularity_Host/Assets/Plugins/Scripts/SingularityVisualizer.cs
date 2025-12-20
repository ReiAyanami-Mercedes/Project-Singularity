using UnityEngine;
using UnityEngine.UI;

public class SingularityVisualizer : MonoBehaviour
{
    public SingularityBridge bridge;
    public Slider totalUsageBar;
    public Text statusText;

    void Update()
    {
        // 如果 Bridge 丢失或未启用，直接跳过逻辑
        if (bridge == null || !bridge.isActiveAndEnabled) return;

        // 更新内存条 UI
        if (totalUsageBar != null)
        {
            totalUsageBar.value = bridge.MemoryUsageRatio;
        }

        // 更新仪表盘文字
        if (statusText != null)
        {
            statusText.text = $"SINGULARITY ECS STATUS\n" +
                              $"ALLOCATED: {bridge.TotalSizeMB} MB\n" +
                              $"USAGE: {(bridge.MemoryUsageRatio * 100):F2}%";
        }
    }
}