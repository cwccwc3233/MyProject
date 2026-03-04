using UnityEngine;
using UnityEngine.Profiling;

public class ProfilerDemo : MonoBehaviour
{
    [Header("热键：1=重计算  2=制造GC  3=生成物体(可选物理)  0=清空已生成物体")]
    public bool autoRun = false;

    [Header("重计算强度（越大越慢）")]
    [Range(1000, 300000)]
    public int computeIterations = 120000;

    [Header("GC 强度（每次分配多少KB）")]
    [Range(1, 4096)]
    public int gcAllocKB = 1024;

    [Header("生成物体数量（用于观察 Rendering/Physics）")]
    [Range(1, 5000)]
    public int spawnCount = 1000;

    [Header("是否给生成的物体加 Rigidbody（会更明显影响 Physics）")]
    public bool addRigidbodies = false;

    private GameObject[] spawned;

    void Update()
    {
        if (autoRun)
        {
            // 自动循环：每隔一段时间制造一次尖峰
            if (Time.frameCount % 120 == 0) HeavyCompute();
            if (Time.frameCount % 180 == 0) MakeGC();
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) HeavyCompute();
        if (Input.GetKeyDown(KeyCode.Alpha2)) MakeGC();
        if (Input.GetKeyDown(KeyCode.Alpha3)) SpawnObjects();
        if (Input.GetKeyDown(KeyCode.Alpha0)) ClearSpawned();
    }

    // 1) 制造 Scripts 时间上升（纯CPU计算）
    void HeavyCompute()
    {
        Profiler.BeginSample("DEMO_HeavyCompute");
        double acc = 0;

        // 故意做一些昂贵的数学运算
        for (int i = 1; i <= computeIterations; i++)
        {
            acc += Mathf.Sqrt(i) * Mathf.Sin(i * 0.001f) * Mathf.Cos(i * 0.002f);
        }

        // 防止编译器过度优化（确保acc被“用到”）
        if (acc < 0) Debug.Log(acc);

        Profiler.EndSample();
    }

    // 2) 制造 GC（一次性分配一堆内存）
    void MakeGC()
    {
        Profiler.BeginSample("DEMO_MakeGC");

        int bytes = gcAllocKB * 1024;

        // 分配大块字节数组 -> 产生明显 GC Alloc
        byte[] junk = new byte[bytes];

        // 做点写入，确保真分配
        for (int i = 0; i < junk.Length; i += 4096)
            junk[i] = (byte)(i % 255);

        Profiler.EndSample();
    }

    // 3) 生成很多物体（让 Rendering / Physics 也可观察）
    void SpawnObjects()
    {
        ClearSpawned();
        Profiler.BeginSample("DEMO_SpawnObjects");

        spawned = new GameObject[spawnCount];
        for (int i = 0; i < spawnCount; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "DemoCube_" + i;

            // 随机摆放
            go.transform.position = new Vector3(
                (i % 50) * 1.2f,
                (i / 250) * 1.2f,
                (i % 20) * 1.2f
            );

            // 可选：加刚体让 Physics 更明显
            if (addRigidbodies)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 1f;
                rb.useGravity = false;
            }

            spawned[i] = go;
        }

        Profiler.EndSample();
    }

    void ClearSpawned()
    {
        if (spawned == null) return;

        Profiler.BeginSample("DEMO_ClearSpawned");
        for (int i = 0; i < spawned.Length; i++)
        {
            if (spawned[i] != null) Destroy(spawned[i]);
        }
        spawned = null;
        Profiler.EndSample();
    }
}
