using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneController : NetworkBehaviour
{
    private static SceneController instance;
    public static SceneController Instance{ get => instance;}
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }
    public override void OnNetworkSpawn()
    {
        if (NetworkManager != null && NetworkManager.SceneManager != null)
            NetworkManager.SceneManager.OnSceneEvent += OnSceneEvent;
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager != null && NetworkManager.SceneManager != null)
            NetworkManager.SceneManager.OnSceneEvent -= OnSceneEvent;
    }
    public void ChangeScene(string sceneName)
    {
        if (IsServer)
            NetworkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        else
            RequestSwitchServerRpc(sceneName);
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestSwitchServerRpc(string sceneName)
    {
        var status = NetworkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        if(status != SceneEventProgressStatus.Started)
        {
            Debug.Log("场景加载出错");
        }
    }

     private void OnSceneEvent(SceneEvent sceneEvent)
    {
        if (!IsServer) return;

        // 服务器收到“全员完成加载”的事件
        if (sceneEvent.SceneEventType == SceneEventType.LoadEventCompleted)
        {
            // 你可以在这里开始新场景的逻辑（生成玩家/开始游戏）
            Debug.Log("全员场景加载完成");
        }
    }
}