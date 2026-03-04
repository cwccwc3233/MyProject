using Unity.Netcode;
using UnityEngine;

namespace HelloWorld
{
    public class HelloWorldPlayer : NetworkBehaviour
    {
        public NetworkVariable<Color32> NetColor = new(writePerm: NetworkVariableWritePermission.Server);

        // public NetworkVariable<Vector3> Position = new NetworkVariable<Vector3>();
        public float moveSpeed = 5f;
        public float rotateSpeed = 60f;
        public GameObject bulletPrefab;
        public Transform shootPosition;
        public float coolTime;
        private float currentTime;
        private Renderer targetRenderer;

        public override void OnNetworkSpawn()
        {
            if (targetRenderer == null) targetRenderer = GetComponentInChildren<Renderer>();

            if (IsServer)
                NetColor.Value = GenerateColorFor(OwnerClientId);

            targetRenderer.material.color = NetColor.Value;
        }


        void Update()
        {
            if(IsOwner)
            {
                float h = Input.GetAxis("Horizontal");
                float v = Input.GetAxis("Vertical");
                Vector3 dir = new Vector3(h, 0, v);
                if (dir.sqrMagnitude > 0f)
                {
                    dir.Normalize();
                    MoveTurnServerRpc(dir);
                }

                if(Input.GetMouseButtonDown(1)&&Time.time>currentTime)
                {
                    currentTime = Time.time + coolTime;
                    FireServerRpc();
                }
            }
            //transform.position = Position.Value;
        }

        [Rpc(SendTo.Server)]
        void MoveTurnServerRpc(Vector3 dir)
        {
            transform.Rotate(0f,dir.x * rotateSpeed * Time.deltaTime,0f);
            transform.position += dir.z * moveSpeed * transform.forward * Time.deltaTime;
        }

        [Rpc(SendTo.Server)]
        void FireServerRpc()
        {
            var prefabNO = bulletPrefab.GetComponent<NetworkObject>();
            NetworkPrefabQueuePool.Instance.SpawnFromPool(
                prefabNO,
                shootPosition.position,
                shootPosition.rotation
            );
        }


        private Color32 GenerateColorFor(ulong clientId)
        {
            // 简单：用 clientId 做种子，保证每个客户端稳定不同
            // 也可以换成你自己的颜色表。
            var rng = new System.Random(unchecked((int)(clientId * 9973u + 12345u)));
            byte r = (byte)rng.Next(50, 256);
            byte g = (byte)rng.Next(50, 256);
            byte b = (byte)rng.Next(50, 256);
            return new Color32(r, g, b, 255);
        }
    }
}
