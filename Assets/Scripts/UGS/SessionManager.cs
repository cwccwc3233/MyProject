using UnityEngine;
using Unity.Services.Core;
using System;
using Unity.Services.Authentication;
using UnityEngine.UI;
using TMPro;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;

public class SessionManager : MonoBehaviour
{
	public Button create;//创建房间的按钮
	public Button join;//加入房间的按钮
	public TMP_InputField joinCode;//加入所需要输入的房间code
	public TextMeshProUGUI joinCodeText;
	public Button quickJoinBtn;
    public Button matchmakerBtn;

	private ISession currentSession;
	private bool ugsReady = false;
	private bool busy = false;

	async void Start()
	{
		if (create != null) create.onClick.AddListener(OnCreateClicked);
		if (join != null) join.onClick.AddListener(OnJoinClicked);
		if (quickJoinBtn) quickJoinBtn.onClick.AddListener(() => _ = QuickJoin());
        if (matchmakerBtn) matchmakerBtn.onClick.AddListener(() => _ = MatchmakerQueue());

		try
		{
			await UnityServices.InitializeAsync();
			if (AuthenticationService.Instance.IsSignedIn)
			{
				AuthenticationService.Instance.SignOut();
				AuthenticationService.Instance.ClearSessionToken();
			}
			await AuthenticationService.Instance.SignInAnonymouslyAsync();
			ugsReady = true;
			Debug.Log($"Sign in anonymously succeeded! PlayerID: {AuthenticationService.Instance.PlayerId}");
		}
		catch (Exception e)
		{
			Debug.LogException(e);
		}
	}


	private async void OnCreateClicked()
	{
		await StartSessionAsHost();
	}

	

	private async Task StartSessionAsHost()
	{
		if (!ugsReady)
		{
			Debug.LogWarning("UGS not ready yet.");
			if (joinCodeText != null) joinCodeText.text = "UGS not ready.";
			return;
		}

		try
		{
			if (joinCodeText != null) joinCodeText.text = "Creating session...";

			var options = new SessionOptions
			{
				MaxPlayers = 2,
				Type = "Session"
			}.WithRelayNetwork();

			currentSession = await MultiplayerService.Instance.CreateSessionAsync(options);

			Debug.Log($"Session {currentSession.Id} created! Join code: {currentSession.Code}");
			if (joinCodeText != null) joinCodeText.text = $"Room Code: {currentSession.Code}";

			// 如果你要让创建者成为 Host 并启动 NGO，
			// 这里下一步通常会调用 NetworkManager.Singleton.StartHost();
			// 但你说你只写创建按钮逻辑，我先不强绑 NGO。
		}
		catch (Exception e)
		{
			Debug.LogException(e);
			if (joinCodeText != null) joinCodeText.text = "Create session failed.";
		}
	}

	private async void OnJoinClicked()
	{
		await StartSessionAsClient();
	}

	private async Task StartSessionAsClient()
	{
		if (!ugsReady)
		{
			Debug.LogWarning("UGS not ready yet.");
			if (joinCodeText != null) joinCodeText.text = "UGS not ready.";
			return;
		}

		var code = joinCode != null ? joinCode.text.Trim() : "";
		if (string.IsNullOrEmpty(code))
		{
			Debug.LogWarning("Join code is empty.");
			if (joinCodeText != null) joinCodeText.text = "Please enter a room code.";
			return;
		}

		try
		{
			if (joinCodeText != null) joinCodeText.text = "Joining session...";

			currentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);

			Debug.Log($"Joined session! SessionId: {currentSession.Id}");
			if (joinCodeText != null) joinCodeText.text = $"Joined! SessionId: {currentSession.Id}";
		}
		catch (Exception e)
		{
			Debug.LogException(e);
			if (joinCodeText != null) joinCodeText.text = "Join session failed.";
		}
	}

	 private void Update()
    {
        // 按 L 查询并打印
        if (Input.GetKeyDown(KeyCode.L))
        {
            _ = QueryAndLogSessions();
        }
    }

    private async Task QueryAndLogSessions()
    {
        if (!ugsReady)
        {
            Debug.LogWarning("UGS not ready yet.");
            return;
        }

        try
        {
            // QuerySessionsOptions 的字段会随版本略有差异；
            // 下面用最保守写法：不加过滤条件，先拉一页出来。
            var queryOptions = new QuerySessionsOptions
            {
                // 常见可用字段（若你版本没有就删掉对应行）：
                // Count = 25,                 // 每次最多返回多少条
                // Skip = 0,                   // 分页
                // Filters = new List<FilterOption> { ... },
                // Order = new List<OrderOption> { ... }
            };

            Debug.Log("Querying sessions...");
            var result = await MultiplayerService.Instance.QuerySessionsAsync(queryOptions);

            // result 的类型在不同版本可能叫 QuerySessionsResults / SessionQueryResults 等
            // 但一般都会有 Sessions 集合
            if (result == null || result.Sessions == null)
            {
                Debug.Log("Query result is empty or API shape differs. Check SDK version.");
                return;
            }

            Debug.Log($"Found {result.Sessions.Count} sessions:");
            foreach (var s in result.Sessions)
            {
                // 常见字段：Id / Code / MaxPlayers / Players / Properties / Name / IsPrivate 等
                // 不同版本字段名略有差别，你看编译器提示补齐即可
                Debug.Log($"- SessionId={s.Id}, Code={s.Name}, Players={s.AvailableSlots}/{s.MaxPlayers}, Name={s.Name}");
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

	 private async Task QuickJoin()
    {
        if (!ugsReady || busy) return;
        busy = true;

        try
        {
            Debug.Log("QuickJoin: searching existing sessions...");

            var quickJoinOptions = new QuickJoinOptions
            {
                Timeout = TimeSpan.FromSeconds(5),
                CreateSession = false, // ✅ 只加入现有房间，不自动创建
            };

            var sessionOptions = new SessionOptions
            {
                MaxPlayers = 2,
                Type = "Session",
            }.WithRelayNetwork();

            currentSession = await MultiplayerService.Instance.MatchmakeSessionAsync(quickJoinOptions, sessionOptions);

            Debug.Log($"QuickJoin success! SessionId={currentSession.Id} Code={currentSession.Code}");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Debug.Log("QuickJoin failed (likely no available public session).");
        }
        finally
        {
            busy = false;
        }
    }


	private async Task MatchmakerQueue()
	{
		if (!ugsReady || busy) return;
		busy = true;

		var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(10));

		try
		{
			Debug.Log("Matchmaker: queueing...");

			var matchmakerOptions = new MatchmakerOptions
			{
				QueueName = "Friendly" // ✅ 你在 Dashboard 里创建/配置的队列名
			};

			var sessionOptions = new SessionOptions
			{
				MaxPlayers = 2
			}.WithRelayNetwork(); // ✅ 推荐用 Relay，Direct 很容易 NAT/端口问题

			currentSession = await MultiplayerService.Instance.MatchmakeSessionAsync(matchmakerOptions, sessionOptions, cts.Token);

			Debug.Log($"Matchmaker success! SessionId={currentSession.Id} Code={currentSession.Code}");
		}
		catch (OperationCanceledException)
		{
			Debug.Log("Matchmaker canceled/timeout.");
		}
		catch (Exception e)
		{
			Debug.LogException(e);
			Debug.Log("Matchmaker failed (check queue name/config in dashboard).");
		}
		finally
		{
			busy = false;
			cts.Dispose();
		}
	}
}
