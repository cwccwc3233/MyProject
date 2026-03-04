using System.Collections; // 协程需要
using Unity.Netcode; // NGO
using UnityEngine; // Unity

public class RpcTest : NetworkBehaviour // 网络行为
{
    [SerializeField] private float intervalSeconds = 5f; // 每隔几秒发一次（Inspector可改）
    [SerializeField] private int maxCount = -1; // 发送次数上限；-1 表示无限

    private Coroutine _loop; // 协程句柄
    private int _value; // 计数值

    public override void OnNetworkSpawn() // 网络生成时
    {
        // 只在“拥有者客户端”启动循环；Server 不启动，避免 Host 重复发（你也可以按需求改） // 注释
        if (IsOwner && !IsServer) // 如果我是拥有者且不是服务器
        {
            _loop = StartCoroutine(SendLoop()); // 开启定时发送协程
        }
    }

    public override void OnNetworkDespawn() // 网络对象销毁时
    {
        if (_loop != null) // 如果协程存在
        {
            StopCoroutine(_loop); // 停止协程
            _loop = null; // 清空引用
        }
    }

    private IEnumerator SendLoop() // 定时发送协程
    {
        while (maxCount < 0 || _value < maxCount) // 若无限或未达到上限
        {
            yield return new WaitForSeconds(intervalSeconds); // 等待 intervalSeconds 秒

            if (!IsSpawned) yield break; // 对象已不在网络中就退出
            if (!IsOwner) yield break; // 失去 ownership 就退出（防止中途换Owner）

            ServerOnlyRpc(_value, NetworkObjectId); // 发给服务器一次
            _value++; // value 自增
        }
    }

    [Rpc(SendTo.Server)] // 客户端 -> 服务器
    private void ServerOnlyRpc(int value, ulong sourceNetworkObjectId)
    {
        Debug.Log($"Server Received RPC #{value} on NetworkObject #{sourceNetworkObjectId}"); // 服务器打印
        ClientAndHostRpc(value, sourceNetworkObjectId); // 服务器广播一次
    }

    [Rpc(SendTo.ClientsAndHost)] // 服务器 -> 所有人
    private void ClientAndHostRpc(int value, ulong sourceNetworkObjectId)
    {
        Debug.Log($"Client/Host Received RPC #{value} on NetworkObject #{sourceNetworkObjectId}"); // 所有人打印

        // ✅ 注意：这里不再回发 ServerOnlyRpc，否则会又变成 ping-pong // 注释
    }
}
