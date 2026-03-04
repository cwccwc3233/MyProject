using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class NetworkObjectPool : SingletonMono<NetworkObjectPool>
{
    [System.Serializable]
    public class PoolItem
    {
        public NetworkObject prefab;   // 必须是带 NetworkObject 的 prefab
        public int prewarmCount = 1;  // 预热数量
    }

    [Header("Prewarm Pools (Server only)")]
    [SerializeField] private List<PoolItem> prewarm = new();

    // key: prefab.name  value: queue of network objects
    private readonly Dictionary<string, Queue<NetworkObject>> _pool = new Dictionary<string, Queue<NetworkObject>>();

    private GameObject root;
    void Start()
    {
        // 只需要服务器预热（Host 也算 Server）
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        foreach (var item in prewarm)
        {
            if (item.prefab == null || item.prewarmCount <= 0) continue;

            for (int i = 0; i < item.prewarmCount; i++)
            {
                var no = Instantiate(item.prefab);
                PushObject(no);
            }
        }
    }
    /// <summary>
    /// 服务器：从池里取一个网络对象并 Spawn。
    /// </summary>
    public NetworkObject GetObject(NetworkObject prefab, Vector3 pos, Quaternion rot, ulong? ownerClientId = null)
    {
        NetworkObject nobj;
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
        {
            Debug.LogError("NetworkObjectPool.Get 只能在 Server/Host 上调用！");
            return null;
        }

        string key = prefab.name;
        if (!_pool.ContainsKey(key)||_pool[key].Count == 0)
        {
            nobj = Instantiate(prefab);
            PushObject(nobj);
            // if(root == null) root = new GameObject("ObjectPool");

            // GameObject childPool = GameObject.Find(prefab.name + "Pool"); // 查找该对象的子对象池
            // if (!childPool)
            // {
            //     childPool = new GameObject(prefab.name + "Pool"); // 如果该对象的子对象池不存在，则创建一个新的子对象池
            //     childPool.transform.SetParent(root.transform); // 将该子对象池加入对象池父物体中
            // }
            // nobj.transform.SetParent(childPool.transform); // 将新的对象加入该对象的子对象池中
        }
        nobj = _pool[key].Dequeue();
        nobj.transform.SetPositionAndRotation(pos, rot);
        nobj.gameObject.SetActive(true);

        // 作为普通网络对象 Spawn
        if (ownerClientId.HasValue)
            nobj.SpawnWithOwnership(ownerClientId.Value, true);
        else
            nobj.Spawn(true);

        return nobj;
    }

    /// <summary>
    /// 服务器：把网络对象回收到池里（Despawn + 入队）。
    /// </summary>
    public void PushObject(NetworkObject no)
    {
        if (no == null) return;

        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
        {
            Debug.LogError("NetworkObjectPool.Return 只能在 Server/Host 上调用！");
            return;
        }

        if (no.IsSpawned)
            no.Despawn(false); // false: 不 Destroy，只是 Despawn

        string key = no.name.Replace("(Clone)", string.Empty);

        if (!_pool.TryGetValue(key, out var q))
        {
            q = new Queue<NetworkObject>();
            _pool[key] = q;
        }

        // 归位到池根节点，禁用
        q.Enqueue(no);
        no.gameObject.SetActive(false);
    }

}
