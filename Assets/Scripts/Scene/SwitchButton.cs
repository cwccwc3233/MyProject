using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SwitchButton : MonoBehaviour
{
    public Button button;
    public string sceneName;
    void OnEnable()
    {
        button.onClick.AddListener(ChangeScene);
    }

    void OnDisable()
    {
        button.onClick.RemoveListener(ChangeScene);
    }

    private void ChangeScene()
    {
        SceneController.Instance.ChangeScene(sceneName);
    }
}
