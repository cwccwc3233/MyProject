using Unity.Netcode;
using UnityEngine;

public struct InstantiateData : INetworkSerializable
{
    public Color32 Color;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Color);
    }
}
