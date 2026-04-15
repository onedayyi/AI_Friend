using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Networking;
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;

// 数据容器类
[System.Serializable]
public class SimpleMessage
{
    public string role;
    public string content;
}

[System.Serializable]
public class SimpleChatRequest
{
    public string model;
    public List<SimpleMessage> messages;
    public float temperature;
    public int max_tokens;
}

[System.Serializable]
public class SimpleChatResponse
{
    public SimpleChoice[] choices;
}

[System.Serializable]
public class SimpleChoice
{
    public SimpleMessage message;
}

public class AIChatManager : MonoBehaviour
{
    [Header("=== UI组件 ===")]
    public TMP_InputField inputField;
    public Button sendButton;
    public TMP_Text chatDisplayText;
    public TMP_Text statusText;
    public ScrollRect chatScrollRect;

    [Header("=== API配置 ===")]
    public string apiKey = "你的API密钥";
    public string apiUrl = "https://api.deepseek.com/v1/chat/completions";
    public string modelName = "deepseek-chat";

    [Header("=== 对话设置 ===")]
    public float temperature = 0.8f;
    public int maxTokens = 200;
    public int maxHistoryMessages = 20;

    [Header("=== 系统提示词 ===")]
    [TextArea(3, 5)]
    public string baseSystemPrompt = "你是一个友好的游戏助手，用简短的中文回复玩家。";

    [Header("=== 动态数据源（运行时自动收集）===")]
    public bool enablePositionData = true;      // 是否添加位置信息
    public bool enableMapData = true;           // 是否添加地图信息
    public bool enableFunctionList = true;      // 是否添加功能列表

    [Header("=== 功能列表（告诉AI可以做什么）===")]
    public List<FunctionInfo> availableFunctions = new List<FunctionInfo>();

    [Header("=== 游戏组件引用 ===")]
    public AIMovement aiMovement;
    public MapManager mapManager;

    // ========== 公开的对话历史（用于调试和测试）==========
    [Header("=== 对话历史（只读，用于调试）===")]
    [SerializeField]
    private List<SimpleMessage> conversationHistory = new List<SimpleMessage>();

    // 公开的对话历史数组（供外部访问）
    public SimpleMessage[] ConversationHistory => conversationHistory.ToArray();

    // 最后发送给AI的完整请求（用于调试）
    private string lastSentJson = "";
    public string LastSentJson => lastSentJson;

    // 上次发送的数据记录
    private Vector3Int lastSentPosition;
    private string lastSentMapInfo = "";

    void Start()
    {
        // 自动查找组件
        if (aiMovement == null) aiMovement = FindObjectOfType<AIMovement>();
        if (mapManager == null) mapManager = FindObjectOfType<MapManager>();

        // 初始化默认功能列表
        InitializeDefaultFunctions();

        // 初始化系统提示词（只添加一次）
        conversationHistory.Clear();
        conversationHistory.Add(new SimpleMessage { role = "system", content = baseSystemPrompt });

        // 绑定UI
        if (sendButton != null) sendButton.onClick.AddListener(OnSendButtonClick);
        if (inputField != null) inputField.onSubmit.AddListener(delegate { OnSendButtonClick(); });

        AppendToChat("AI: 你好！我是你的AI助手，有什么可以帮你的吗？");
        UpdateStatus("就绪");

        // 打印初始状态（调试用）
        Debug.Log($"[AIChatManager] 初始化完成，系统提示词长度: {baseSystemPrompt.Length}");
    }

    void InitializeDefaultFunctions()
    {
        if (availableFunctions.Count == 0)
        {
            availableFunctions.Add(new FunctionInfo
            {
                functionName = "移动",
                format = "[MOVE:x,y,z]",
                description = "移动到指定坐标，x和z范围0-9，y范围0-2",
                example = "[MOVE:5,0,3]"
            });
        }
    }

    public void OnSendButtonClick()
    {
        if (inputField == null || string.IsNullOrWhiteSpace(inputField.text))
            return;

        string userInput = inputField.text.Trim();
        AppendToChat($"<color=#00FF00>我: {userInput}</color>");
        inputField.text = "";
        StartCoroutine(SendToAI(userInput));
    }

    IEnumerator SendToAI(string userMessage)
    {
        UpdateStatus("AI思考中...");

        // ========== 核心：构建增强的用户消息 ==========
        string enhancedUserMessage = BuildEnhancedMessage(userMessage);

        // 添加到对话历史
        conversationHistory.Add(new SimpleMessage { role = "user", content = enhancedUserMessage });

        // 限制历史长度
        TrimHistory();

        // 构建请求
        SimpleChatRequest request = new SimpleChatRequest
        {
            model = modelName,
            messages = conversationHistory,
            temperature = temperature,
            max_tokens = maxTokens
        };

        string jsonBody = JsonConvert.SerializeObject(request);
        lastSentJson = jsonBody;  // 保存用于调试

        // 调试输出（可选的，正式版可以注释掉）
        Debug.Log($"[API请求] 历史消息数: {conversationHistory.Count}, Token估算: ~{jsonBody.Length / 4}");

        using (UnityWebRequest webRequest = new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = webRequest.downloadHandler.text;

                try
                {
                    SimpleChatResponse response = JsonConvert.DeserializeObject<SimpleChatResponse>(jsonResponse);

                    if (response?.choices != null && response.choices.Length > 0)
                    {
                        string aiReply = response.choices[0].message.content;

                        conversationHistory.Add(new SimpleMessage { role = "assistant", content = aiReply });
                        TrimHistory();

                        // 解析并执行指令
                        string displayMessage = ParseAndExecuteCommands(aiReply);
                        AppendToChat($"<color=#00BFFF>AI: {displayMessage}</color>");
                        UpdateStatus("就绪");

                        if (chatScrollRect != null)
                            chatScrollRect.verticalNormalizedPosition = 0f;
                    }
                    else
                    {
                        AppendToChat("<color=#FF0000>AI: 返回格式错误</color>");
                        UpdateStatus("解析错误");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"解析失败: {e.Message}\n响应内容: {jsonResponse}");
                    AppendToChat($"<color=#FF0000>AI: 响应解析失败</color>");
                    UpdateStatus("解析失败");
                }
            }
            else if (webRequest.responseCode == 402)
            {
                AppendToChat("<color=#FF0000>AI: 账户余额不足</color>");
                UpdateStatus("余额不足");
            }
            else
            {
                Debug.LogError($"请求失败: {webRequest.responseCode} - {webRequest.error}");
                AppendToChat($"<color=#FF0000>AI: 请求失败 - {webRequest.error}</color>");
                UpdateStatus("连接失败");
            }
        }
    }

    /// <summary>
    /// 构建增强消息 - 核心方法，按需添加数据
    /// </summary>
    string BuildEnhancedMessage(string originalMessage)
    {
        StringBuilder sb = new StringBuilder();

        // 1. 添加位置信息
        if (enablePositionData && aiMovement != null)
        {
            Vector3Int pos = aiMovement.GetCurrentPosition();
            sb.AppendLine($"[位置:{pos.x},{pos.y},{pos.z}]");
            lastSentPosition = pos;
        }

        // 2. 添加地图信息
        if (enableMapData && mapManager != null)
        {
            string mapInfo = $"[地图:{mapManager.mapWidth}x{mapManager.mapHeight}x{mapManager.mapDepth}]";
            if (mapInfo != lastSentMapInfo)
            {
                sb.AppendLine(mapInfo);
                sb.AppendLine($"[地面高度:Y=0层可行走]");
                lastSentMapInfo = mapInfo;
            }
        }

        // 3. 添加功能列表
        if (enableFunctionList && availableFunctions.Count > 0)
        {
            sb.AppendLine("[可用功能:]");
            foreach (var func in availableFunctions)
            {
                sb.AppendLine($"  - {func.functionName}: {func.format} ({func.description})");
            }
        }

        // 4. 添加分隔线和玩家消息
        if (sb.Length > 0)
        {
            sb.AppendLine("---");
        }
        sb.Append($"玩家: {originalMessage}");

        return sb.ToString();
    }

    /// <summary>
    /// 解析并执行AI指令
    /// </summary>
    string ParseAndExecuteCommands(string aiReply)
    {
        string result = aiReply;

        if (aiMovement != null)
        {
            Match moveMatch = Regex.Match(aiReply, @"\[MOVE:(-?\d+),(-?\d+),(-?\d+)\]");
            if (moveMatch.Success)
            {
                int x = int.Parse(moveMatch.Groups[1].Value);
                int y = int.Parse(moveMatch.Groups[2].Value);
                int z = int.Parse(moveMatch.Groups[3].Value);

                // 边界检查
                if (mapManager != null)
                {
                    if (x >= 0 && x < mapManager.mapWidth &&
                        y >= 0 && y < mapManager.mapHeight &&
                        z >= 0 && z < mapManager.mapDepth)
                    {
                        aiMovement.MoveToGridPosition(new Vector3Int(x, y, z));
                        AppendToChat($"<color=#FFFF00>系统: AI正在移动到 ({x}, {y}, {z})</color>");
                    }
                    else
                    {
                        AppendToChat($"<color=#FF0000>系统: 坐标 ({x},{y},{z}) 超出地图范围！</color>");
                    }
                }
                else
                {
                    aiMovement.MoveToGridPosition(new Vector3Int(x, y, z));
                }

                result = result.Replace(moveMatch.Value, "").Trim();
            }
        }

        return result;
    }

    void TrimHistory()
    {
        while (conversationHistory.Count > maxHistoryMessages)
        {
            // 保留系统提示词，删除最早的对话
            if (conversationHistory[0].role == "system")
            {
                conversationHistory.RemoveAt(1);
            }
            else
            {
                conversationHistory.RemoveAt(0);
            }
        }
    }

    void AppendToChat(string message)
    {
        if (chatDisplayText != null)
            chatDisplayText.text += message + "\n";
    }

    void UpdateStatus(string status)
    {
        if (statusText != null)
            statusText.text = status;
        Debug.Log($"状态: {status}");
    }

    // ========== 公开方法 ==========

    /// <summary>
    /// 清空对话历史
    /// </summary>
    public void ClearChat()
    {
        conversationHistory.Clear();
        conversationHistory.Add(new SimpleMessage { role = "system", content = baseSystemPrompt });
        if (chatDisplayText != null)
            chatDisplayText.text = "";
        AppendToChat("AI: 对话已重置，有什么可以帮你的吗？");
        UpdateStatus("已重置");
        Debug.Log("[AIChatManager] 对话历史已清空");
    }

    /// <summary>
    /// 获取完整对话历史（用于调试）
    /// </summary>
    public List<SimpleMessage> GetConversationHistory()
    {
        return conversationHistory;
    }

    /// <summary>
    /// 添加自定义系统消息
    /// </summary>
    public void AddSystemMessage(string content)
    {
        conversationHistory.Add(new SimpleMessage { role = "system", content = content });
        Debug.Log($"[AIChatManager] 添加系统消息: {content}");
    }

    /// <summary>
    /// 添加自定义功能
    /// </summary>
    public void AddFunction(FunctionInfo function)
    {
        availableFunctions.Add(function);
        Debug.Log($"[AIChatManager] 添加功能: {function.functionName}");
    }

    /// <summary>
    /// 移除功能
    /// </summary>
    public void RemoveFunction(string functionName)
    {
        availableFunctions.RemoveAll(f => f.functionName == functionName);
    }

    /// <summary>
    /// 打印当前状态（调试用）
    /// </summary>
    public void PrintDebugInfo()
    {
        Debug.Log($"=== AI Chat Manager 调试信息 ===");
        Debug.Log($"对话历史条数: {conversationHistory.Count}");
        Debug.Log($"可用功能数: {availableFunctions.Count}");
        Debug.Log($"位置数据启用: {enablePositionData}");
        Debug.Log($"地图数据启用: {enableMapData}");
        Debug.Log($"上次发送JSON长度: {lastSentJson.Length}");
    }
}

/// <summary>
/// 功能信息结构体
/// </summary>
[System.Serializable]
public class FunctionInfo
{
    public string functionName;   // 功能名称
    public string format;         // 调用格式
    public string description;    // 描述
    public string example;        // 示例
}