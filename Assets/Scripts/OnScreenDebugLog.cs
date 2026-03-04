using System.Collections.Generic; // 引入队列容器
using UnityEngine; // Unity 基础API

public class OnScreenDebugLog : MonoBehaviour // 屏幕日志显示器
{ // 类开始
    public int maxLines = 18; // 屏幕最多显示多少行日志
    public bool showStackTraceForErrors = false; // 是否为错误显示堆栈（开启会更长更乱）

    private readonly Queue<string> _lines = new Queue<string>(); // 用队列保存最近日志
    private Vector2 _scroll; // 滚动位置

    private void OnEnable() // 启用时调用
    { // 开始
        Application.logMessageReceived += OnLog; // 订阅Unity全局日志回调
    } // 结束

    private void OnDisable() // 禁用时调用
    { // 开始
        Application.logMessageReceived -= OnLog; // 取消订阅，避免重复订阅导致日志翻倍
    } // 结束

    private void OnLog(string condition, string stackTrace, LogType type) // 日志回调
    { // 开始
        string msg = $"[{type}] {condition}"; // 把日志类型+内容拼成一行
        _lines.Enqueue(msg); // 入队保存
        if (showStackTraceForErrors && (type == LogType.Error || type == LogType.Exception)) // 如果要显示堆栈
        { // 开始
            _lines.Enqueue(stackTrace); // 把堆栈也入队
        } // 结束
        while (_lines.Count > maxLines) // 超过最大行数就丢弃最老的
        { // 开始
            _lines.Dequeue(); // 出队
        } // 结束
    } // 结束

    private void OnGUI() // 立即模式GUI绘制
    { // 开始
        int w = Mathf.Min(900, Screen.width - 20); // 面板宽度
        int h = Mathf.Min(420, Screen.height - 20); // 面板高度
        GUILayout.BeginArea(new Rect(100, 100, w, h), GUI.skin.box); // 左上角画一个面板
        GUILayout.Label("Debug.Log (On-Screen)"); // 标题
        _scroll = GUILayout.BeginScrollView(_scroll); // 允许滚动
        foreach (var line in _lines) // 遍历每一行
        { // 开始
            GUILayout.Label(line); // 显示一行
        } // 结束
        GUILayout.EndScrollView(); // 结束滚动
        GUILayout.EndArea(); // 结束面板区域
    } // 结束
} // 类结束
