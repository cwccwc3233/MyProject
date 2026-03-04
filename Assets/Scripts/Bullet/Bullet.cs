using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class Bullet : NetworkBehaviour
{
    public float shootSpeed;
    public float lifeTime;
    private Rigidbody rb;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public override void OnNetworkSpawn()
    {
        rb = GetComponent<Rigidbody>();
        if (IsServer)
        {
            // 服务器驱动子弹飞行
            rb.velocity = transform.forward * shootSpeed;
            Invoke(nameof(Despawn), lifeTime);
        }
    }

    private void Despawn()
    {
        if (IsServer && NetworkObject != null && NetworkObject.IsSpawned)
            NetworkPrefabQueuePool.Instance.DespawnToPool(NetworkObject);
    }
}
