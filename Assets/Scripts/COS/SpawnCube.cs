using UnityEngine;
using UnityEngine.AddressableAssets;

public class SpawnCube : MonoBehaviour
{
    async void Start()
    {
        // 从远程 Addressables 加载并实例化
        var handle = Addressables.InstantiateAsync("Cube", Vector3.zero, Quaternion.identity);
        await handle.Task;
    }
}