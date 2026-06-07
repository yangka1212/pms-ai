namespace PmsAi.Api.Controllers;

/// <summary>对话请求体：会话 ID + 用户这轮说的话。</summary>
public record ChatRequest(string SessionId, string Message);
