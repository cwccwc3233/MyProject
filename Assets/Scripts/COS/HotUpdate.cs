using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class HotUpdate : MonoBehaviour
{
    [Header("更新范围（Addressables Label）")]
    public List<string> updateLabels = new List<string> { "hotupdate" };

    [Header("可选：是否在无更新时也强制走一遍下载（一般不需要）")]
    public bool forceDownload = false;

    // (progress 0~1, stageText)
    public Action<float, string> OnProgress;

    async void Start()
    {
        try
        {
            await RunHotUpdate();
            Debug.Log("[HotUpdate] Done. Enter game.");
            // SceneManager.LoadScene("Main");
        }
        catch (Exception e)
        {
            Debug.LogError($"[HotUpdate] Failed: {e}");
        }
    }

    public async Task RunHotUpdate()
    {
        // 0) 初始化（建议：让启动流程更稳定）
        OnProgress?.Invoke(0f, "Initializing...");
        await Addressables.InitializeAsync().Task;

        // 1) 检查 Catalog 更新
        OnProgress?.Invoke(0.02f, "Checking catalog...");
        var checkHandle = Addressables.CheckForCatalogUpdates(false);
        List<string> catalogsToUpdate = await checkHandle.Task;
        Addressables.Release(checkHandle);

        bool hasCatalogUpdate = catalogsToUpdate != null && catalogsToUpdate.Count > 0;

        // 2) 更新 Catalog
        if (hasCatalogUpdate)
        {
            OnProgress?.Invoke(0.05f, "Updating catalog...");
            var updateHandle = Addressables.UpdateCatalogs(catalogsToUpdate, false);
            await updateHandle.Task;
            Addressables.Release(updateHandle);
        }

        // 3) 计算每个 label 需要下载多少 & 汇总 totalBytes
        OnProgress?.Invoke(0.08f, "Calculating download size...");
        var labelNeedBytes = new Dictionary<string, long>();
        long totalBytes = 0;

        foreach (var label in updateLabels)
        {
            var sizeHandle = Addressables.GetDownloadSizeAsync(label);
            long size = await sizeHandle.Task;
            Addressables.Release(sizeHandle);

            labelNeedBytes[label] = size;
            totalBytes += size;

            Debug.Log($"[HotUpdate] label={label} downloadSize={size} bytes");
        }

        // 4) 没有需要下载的内容
        if (!forceDownload && totalBytes <= 0)
        {
            OnProgress?.Invoke(1f, hasCatalogUpdate ? "Catalog updated (no content download)" : "No updates");
            return;
        }

        // 5) 逐 label 下载，并且统计全局已下载
        long downloadedGlobal = 0;

        float baseProgress = 0.1f;
        float perLabelSpan = updateLabels.Count > 0 ? (0.9f / updateLabels.Count) : 0.9f;

        for (int i = 0; i < updateLabels.Count; i++)
        {
            string label = updateLabels[i];
            long labelTotal = labelNeedBytes.TryGetValue(label, out var v) ? v : 0;

            OnProgress?.Invoke(baseProgress + perLabelSpan * i,
                $"Downloading: {label}\n" +
                $"Total: {FormatBytes(totalBytes)}");

            var dlHandle = Addressables.DownloadDependenciesAsync(label, false);

            // 用于速度估算
            long lastDownloaded = 0;
            float lastTime = Time.realtimeSinceStartup;
            float speedBytesPerSec = 0f;

            while (!dlHandle.IsDone)
            {
                // 注意：GetDownloadStatus() 才能拿到字节级别进度（比 PercentComplete 更有用）
                var st = dlHandle.GetDownloadStatus();

                long labelDownloaded = (long)st.DownloadedBytes;
                long labelTotalBytes = (long)st.TotalBytes; // 通常等于 labelTotal，但以 status 为准更靠谱

                // 更新速度（简易平滑）
                float now = Time.realtimeSinceStartup;
                float dt = Mathf.Max(0.0001f, now - lastTime);
                long delta = labelDownloaded - lastDownloaded;
                float instSpeed = delta / dt;
                speedBytesPerSec = Mathf.Lerp(speedBytesPerSec, instSpeed, 0.25f);

                lastDownloaded = labelDownloaded;
                lastTime = now;

                // 全局已下载 = 前面 label 完成量 + 当前 label 已下载量
                downloadedGlobal = SumCompletedLabels(i, updateLabels, labelNeedBytes) + labelDownloaded;

                float overall01 = totalBytes > 0 ? (float)downloadedGlobal / totalBytes : dlHandle.PercentComplete;
                float overallProgress = Mathf.Lerp(baseProgress, 1f, overall01);

                string text =
                    $"Downloading: {label}  {(labelTotalBytes > 0 ? (labelDownloaded * 100f / labelTotalBytes) : (dlHandle.PercentComplete * 100f)):0}%\n" +
                    $"This label: {FormatBytes(labelDownloaded)} / {FormatBytes(labelTotalBytes > 0 ? labelTotalBytes : labelTotal)}\n" +
                    $"Total: {FormatBytes(downloadedGlobal)} / {FormatBytes(totalBytes)}\n" +
                    $"Speed: {FormatBytes((long)speedBytesPerSec)}/s";

                OnProgress?.Invoke(overallProgress, text);

                await Task.Yield();
            }

            if (dlHandle.Status != AsyncOperationStatus.Succeeded)
            {
                var ex = dlHandle.OperationException;
                Addressables.Release(dlHandle);
                throw new Exception($"DownloadDependencies failed for label={label}: {ex}");
            }

            // 当前 label 完成后，把它计入已完成（防止 status 的 totalBytes 为 0 时出现跳变）
            downloadedGlobal = SumCompletedLabels(i + 1, updateLabels, labelNeedBytes);

            Addressables.Release(dlHandle);
        }

        OnProgress?.Invoke(1f, $"Update complete\nTotal: {FormatBytes(totalBytes)}");
    }

    // 计算前 N 个 label（已完成的）按 sizeHandle 得到的“应下载量”之和
    private static long SumCompletedLabels(int completedCount, List<string> labels, Dictionary<string, long> labelNeedBytes)
    {
        long sum = 0;
        int n = Mathf.Clamp(completedCount, 0, labels.Count);
        for (int k = 0; k < n; k++)
        {
            if (labelNeedBytes.TryGetValue(labels[k], out var bytes))
                sum += bytes;
        }
        return sum;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 0) return "0 B";
        const double KB = 1024.0;
        const double MB = KB * 1024.0;
        const double GB = MB * 1024.0;

        if (bytes >= GB) return $"{bytes / GB:0.00} GB";
        if (bytes >= MB) return $"{bytes / MB:0.00} MB";
        if (bytes >= KB) return $"{bytes / KB:0.0} KB";
        return $"{bytes} B";
    }
}