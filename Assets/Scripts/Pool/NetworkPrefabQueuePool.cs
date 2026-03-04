using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 多Prefab + 队列池化 + NGO PrefabHandler（客户端不Destroy/Instantiate，而是复用）
/// 用法：
/// 1) 把这个脚本挂到场景里（建议和 NetworkManager 同场景常驻）
/// 2) 在 prewarm 里配置要池化的 NetworkObject prefab 及数量
/// 3) 服务器生成：SpawnFromPool(prefab, pos, rot, ownerClientId?)
/// 4) 服务器回收：DespawnToPool(networkObject)
/// </summary>
public class NetworkPrefabQueuePool : SingletonMono<NetworkPrefabQueuePool>
{
    [System.Serializable]
    public class PoolItem
    {
        public NetworkObject prefab;      // 必须带 NetworkObject
        public int prewarmCount = 0;      // 预热数量（建议客户端也预热）
    }

    [Header("提前生成")]
    [SerializeField] private List<PoolItem> prewarm = new();

    // 每个prefab一个队列（本机本地池：Server/Client 都有一份）
    public readonly Dictionary<NetworkObject, Queue<NetworkObject>> _poolByPrefab = new();
    //private readonly Dictionary<uint, NetworkObject> _prefabByHash = new();

    // 每个prefab对应一个 handler（因为 handler 的 Instantiate 回调里拿不到 prefab 参数）
    private readonly Dictionary<NetworkObject, PrefabQueueHandler> _handlers = new();

    private bool _registered;

    protected override void Awake()
    {
        // 先建表，避免后面查不到
        foreach (var item in prewarm)
        {
            if (item.prefab == null) continue;
            EnsurePoolCreated(item.prefab);
        }
        base.Awake();
    }

    private void Start()
    {
        TryRegisterHandlers();
        PrewarmAllLocal(); // Server/Client 都预热本地实例（客户端才不会每次 Spawn 都 Instantiate）
    }

    private void OnDestroy()
    {
        UnregisterHandlers();
    }


    /// <summary>
    /// 服务器：从池里取一个对象 Spawn（客户端会通过 handler 从自己的池里取，不会Destroy/Instantiate）
    /// </summary>
    public NetworkObject SpawnFromPool(NetworkObject prefab, Vector3 pos, Quaternion rot, ulong? ownerClientId = null)
    {
        if (!IsServerReady())
        {
            Debug.LogError("SpawnFromPool 只能在 Server/Host 上调用，并且 NetworkManager 已启动。");
            return null;
        }

        if (prefab == null)
        {
            Debug.LogError("SpawnFromPool: prefab == null");
            return null;
        }

        EnsurePoolCreated(prefab);

        var queue = _poolByPrefab[prefab];
        if (queue.Count == 0)
        {
            // 本机池没货就补一个（只影响服务器本机）
            var created = Instantiate(prefab);
            created.gameObject.SetActive(false);
            queue.Enqueue(created);
        }

        var nobj = queue.Dequeue();
        if (nobj == null || nobj.Equals(null))
        {
            //如果切换出现这个错误说明在原厂景预热的对象在新场景中被删除了
            Debug.LogError($"SpawnFromPool: Dequeue 出来是 null/已销毁：{prefab.name}");
            return null;
        }

        nobj.transform.SetPositionAndRotation(pos, rot);
        nobj.gameObject.SetActive(true);

        // 服务器真正发起 Spawn
        if (ownerClientId.HasValue)
            nobj.SpawnWithOwnership(ownerClientId.Value, true);
        else
            nobj.Spawn(true);

        return nobj;
    }

    /// <summary>
    /// 服务器：回收（Despawn(false) + 入池）。客户端会走 handler.Destroy -> SetActive(false)+入池
    /// </summary>
    public void DespawnToPool(NetworkObject prefab)
    {
        if (prefab == null || prefab.Equals(null)) return;

        if (!IsServerReady())
        {
            Debug.LogError("DespawnToPool 只能在 Server/Host 上调用，并且 NetworkManager 已启动。");
            return;
        }

        // 先网络下线（不Destroy）
        if (prefab.IsSpawned)
            prefab.Despawn(false);

        // 本机入池：根据实例名反推 prefab（也可做更严谨映射，这里保持简单稳定）
        var keyPrefab = FindPrefabKeyForInstance(prefab);
        if (keyPrefab == null)
        {
            // 找不到就直接隐藏，避免炸
            prefab.gameObject.SetActive(false);
            return;
        }

        _poolByPrefab[keyPrefab].Enqueue(prefab);
        prefab.gameObject.SetActive(false);
    }


    private bool IsServerReady()
    {
        return NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening;
    }

    public void EnsurePoolCreated(NetworkObject prefab)
    {
        if (!_poolByPrefab.ContainsKey(prefab))
            _poolByPrefab[prefab] = new Queue<NetworkObject>();
    }

    private void TryRegisterHandlers()
    {
        if (_registered) return;
        if (NetworkManager.Singleton == null)
        {
            Debug.LogWarning("NetworkPrefabQueuePool: 场景里还没 NetworkManager.Singleton，稍后再注册。");
            return;
        }

        // 给每个 prefab 注册独立 handler
        foreach (var item in prewarm)
        {
            if (item.prefab == null) continue;

            EnsurePoolCreated(item.prefab);

            if (_handlers.ContainsKey(item.prefab))
                continue;

            var handler = new PrefabQueueHandler(this, item.prefab);
            _handlers[item.prefab] = handler;

            NetworkManager.Singleton.PrefabHandler.AddHandler(item.prefab.gameObject, handler);
        }

        _registered = true;
    }

    private void UnregisterHandlers()
    {
        if (!_registered) return;
        if (NetworkManager.Singleton == null) return;

        foreach (var kv in _handlers)
        {
            var prefab = kv.Key;
            var handler = kv.Value;
            if (prefab != null && prefab.gameObject != null)
                NetworkManager.Singleton.PrefabHandler.RemoveHandler(prefab.gameObject);

            handler.Dispose();
        }

        _handlers.Clear();
        _registered = false;
    }

    private void PrewarmAllLocal()
    {
        // 如果 handlers 还没注册（Start 时 NetworkManager 还没起来），也没关系：本地先预热，之后再注册也能复用
        foreach (var item in prewarm)
        {
            if (item.prefab == null || item.prewarmCount <= 0) continue;

            EnsurePoolCreated(item.prefab);
            var queue = _poolByPrefab[item.prefab];

            // 补足到目标数量
            while (queue.Count < item.prewarmCount)
            {
                var inst = Instantiate(item.prefab);
                inst.gameObject.SetActive(false);
                queue.Enqueue(inst);
            }
        }
    }

    private NetworkObject FindPrefabKeyForInstance(NetworkObject instance)
    {
        // 用 name 去 (Clone) 做一个简单匹配（稳定、够用）
        var instName = instance.name.Replace("(Clone)", string.Empty);

        foreach (var prefab in _poolByPrefab.Keys)
        {
            if (prefab == null) continue;
            if (prefab.name == instName)
                return prefab;
        }

        return null;
    }

}
