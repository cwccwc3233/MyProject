using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UI;
public class AuthUI : MonoBehaviour
{
    public Button login;
    public Button sign;
    public TMP_InputField useName;
    public TMP_InputField password;
    // Start is called before the first frame update
    async void Start()
    {

        await InitUGS();
    }

    void OnEnable()
    {
        login.onClick.AddListener(Login);
        sign.onClick.AddListener(Sign);
    }

    void OnDisable()
    {
        login.onClick.RemoveListener(Login);
        sign.onClick.RemoveListener(Sign);
    }

    private async Task InitUGS()
    {
        try
        {
            await UnityServices.InitializeAsync();

            // 可选：监听过期（断网/刷新失败会触发）
            AuthenticationService.Instance.Expired += () =>
            {
                Debug.LogWarning("Auth session expired. Please sign in again.");
            };

            Debug.Log("UGS initialized.");
        }
        catch (Exception e)
        {
            Debug.LogError($"UGS init failed: {e}");
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }


     // 注册：用户名 + 密码
    public async void OnSignUp(string username, string password)
    {
        try
        {
            await AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(username, password);
            Debug.Log($"SignUp OK. PlayerId={AuthenticationService.Instance.PlayerId}");
        }
        catch (AuthenticationException e)
        {
            Debug.LogError($"SignUp failed: {e.ErrorCode} - {e.Message}");
            // 常见：用户名已存在、密码不符合规则等
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SignUp request failed: {e.ErrorCode} - {e.Message}");
        }
    }

    // 登录：用户名 + 密码
    public async void OnSignIn(string username, string password)
    {
        try
        {
            await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password);
            Debug.Log($"SignIn OK. PlayerId={AuthenticationService.Instance.PlayerId}");
        }
        catch (AuthenticationException e)
        {
            Debug.LogError($"SignIn failed: {e.ErrorCode} - {e.Message}");
            // 常见：密码错误、账号不存在、账号受限等
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SignIn request failed: {e.ErrorCode} - {e.Message}");
        }
    }

    public void PrintStates()
    {
        Debug.Log($"IsSignedIn={AuthenticationService.Instance.IsSignedIn}, " +
                  $"IsAuthorized={AuthenticationService.Instance.IsAuthorized}, " +
                  $"IsExpired={AuthenticationService.Instance.IsExpired}");
    }

    private void Login()
    {
        OnSignIn(useName.text,password.text);
    }

    private void Sign()
    {
        OnSignUp(useName.text,password.text);
    }
    
}
