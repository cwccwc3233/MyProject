using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PrefabQueueHandler : INetworkPrefabInstanceHandler
{
    private readonly NetworkPrefabQueuePool _owner;
    private readonly NetworkObject _prefab;

    public PrefabQueueHandler(NetworkPrefabQueuePool owner, NetworkObject prefab)
    {
        _owner = owner;
        _prefab = prefab;
        _owner.EnsurePoolCreated(_prefab);
    }

    public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
    {
        // 这是“客户端池化”的核心：NGO 需要实例时，从本地队列取，而不是 new
        var queue = _owner._poolByPrefab[_prefab];
        NetworkObject nobj;

        if (queue.Count > 0)
        {
            nobj = queue.Dequeue();
            if (nobj == null || nobj.Equals(null))
            {
                // 队列里有假null，兜底重建
                nobj = Object.Instantiate(_prefab);
            }
        }
        else
        {
            // 客户端池没货就临时 Instantiate（建议加大 prewarmCount 避免走到这）
            nobj = Object.Instantiate(_prefab);
        }

        nobj.transform.SetPositionAndRotation(position, rotation);
        nobj.gameObject.SetActive(true);
        return nobj;
    }

    public void Destroy(NetworkObject networkObject)
    {
        // 这是“客户端不Destroy”的核心：收到 Despawn 时，不销毁，只失活入池
        if (networkObject == null || networkObject.Equals(null))
            return;

        networkObject.gameObject.SetActive(false);
        _owner._poolByPrefab[_prefab].Enqueue(networkObject);
    }

    public void Dispose()
    {
        // 预留：需要时可在这里清理资源
    }
}