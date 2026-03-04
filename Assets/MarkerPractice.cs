using UnityEngine;
using Unity.Profiling;

public class MarkerPractice : MonoBehaviour
{
    [Header("1) CPU 计算强度")]
    public int computeIterations = 300_000;

    [Header("2) GC 分配大小 (KB)")]
    public int gcAllocKB = 256;

    [Header("3) 批量生成物体数量")]
    public int spawnCount = 200;

    // ===== Profiler Markers（性能标记）=====
    static readonly ProfilerMarker M_Update = new ProfilerMarker("DEMO_Update");
    static readonly ProfilerMarker M_HeavyCompute = new ProfilerMarker("DEMO_HeavyCompute");
    static readonly ProfilerMarker M_MakeGC = new ProfilerMarker("DEMO_MakeGC");
    static readonly ProfilerMarker M_Spawn = new ProfilerMarker("DEMO_SpawnCubes");
    static readonly ProfilerMarker M_Clear = new ProfilerMarker("DEMO_ClearSpawned");

    GameObject[] spawned;

    void Update()
    {
        using (M_Update.Auto())
        {
            // 1：制造 CPU Scripts 峰值
            if (Input.GetKeyDown(KeyCode.Alpha1))
                HeavyCompute();

            // 2：制造 GC Allocated In Frame 峰值（下一段时间可能触发 GC）
            if (Input.GetKeyDown(KeyCode.Alpha2))
                MakeGC();

            // 3：制造 Rendering/Batches/Triangles 增长（生成一堆 Cube）
            if (Input.GetKeyDown(KeyCode.Alpha3))
                SpawnCubes();

            // 4：清理生成的 Cube
            if (Input.GetKeyDown(KeyCode.Alpha4))
                ClearSpawned();
        }
    }

    void HeavyCompute()
    {
        using (M_HeavyCompute.Auto())
        {
            double acc = 0;
            for (int i = 1; i <= computeIterations; i++)
            {
                acc += Mathf.Sqrt(i) * Mathf.Sin(i * 0.001f) * Mathf.Cos(i * 0.002f);
            }
            // 防止被优化掉
            if (acc < 0) Debug.Log(acc);
        }
    }

    void MakeGC()
    {
        using (M_MakeGC.Auto())
        {
            int bytes = gcAllocKB * 1024;
            byte[] junk = new byte[bytes]; // 这里会出现 GC Alloc
            for (int i = 0; i < junk.Length; i += 4096)
                junk[i] = (byte)(i & 0xFF);
        }
    }

    void SpawnCubes()
    {
        using (M_Spawn.Auto())
        {
            ClearSpawned();

            spawned = new GameObject[spawnCount];
            for (int i = 0; i < spawnCount; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.position = new Vector3(i % 20, 0, i / 20);
                spawned[i] = go;
            }
        }
    }

    void ClearSpawned()
    {
        using (M_Clear.Auto())
        {
            if (spawned == null) return;
            for (int i = 0; i < spawned.Length; i++)
            {
                if (spawned[i] != null) Destroy(spawned[i]);
            }
            spawned = null;
        }
    }
}
