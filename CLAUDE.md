# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 项目概述

酒旅 PMS（酒店管理系统）AI 助手的最小可运行工程：用自然语言查订单、改房态，背后通过 **Function Calling（工具调用）** 把人话翻译成结构化 PMS 操作。Vue3 前端 + .NET 10 后端，演示用 EF Core 内存库。注释、提交信息、文档均用中文。

## 常用命令

后端（.NET 10，端口 5080）：
```bash
cd backend/PmsAi.Api
dotnet run                 # 启动（自动灌入内存库种子数据）
dotnet build               # 编译
```

前端（Vue3 + Vite，端口 5173）：
```bash
cd frontend
npm install
npm run dev                # 开发服务器（/api 已代理到 5080）
npm run build              # vue-tsc 类型检查 + 生产构建
```

验证后端在线：浏览器打开 `http://localhost:5080/api/rooms` 应看到房态 JSON。
本仓库**没有测试套件**，没有 lint 配置。前端类型检查依赖 `npm run build` 里的 `vue-tsc`。

### 配置大模型

后端依赖 `appsettings.json` 的 `Llm` 节（`BaseUrl` / `ApiKey` / `Model` / `DisableThinking`），任意 OpenAI 兼容服务均可。覆盖方式（避免密钥进库）：
```bash
export Llm__ApiKey=sk-xxxx          # bash
$env:Llm__ApiKey="sk-xxxx"         # PowerShell
```
`DisableThinking=true` 仅用于 Moonshot/Kimi 等思考模型（详见下文「关键约束」），标准 OpenAI 不要开。

## 架构核心原则

**AI 碰不到数据库，只能调两个工具，工具一律落到业务层 `Services/`。** 权限校验、房态流转合法性、审计日志都在业务层兜底——即使大模型幻觉乱给指令也不会污染数据。新增 AI 能力时必须遵守这条边界：工具方法 → 业务服务 → DbContext，绝不让工具直接操作 `PmsDbContext`。

### 请求两条路径

1. **`POST /api/chat`**（`ChatController`）——生产路径。流式 SSE（`text/event-stream`）。`IChatClient` 在 `Program.cs` 挂了 `.UseFunctionInvocation()`，框架自动跑「调模型 → 执行工具 → 回灌结果 → 再调模型」的循环。前端用 `fetch` + `ReadableStream` 读流（EventSource 不支持 POST）。
2. **`POST /api/chat-manual`**（`ManualChatController`）——**教学对照版**，非流式。这里的 `IChatClient` 故意**不挂** `.UseFunctionInvocation()`，用一个手写 `for` 循环（上限 5 轮）复现框架内部那套工具调用循环，并返回 `trace` 记录每轮发生了什么。改 chat 逻辑时注意两处可能需要同步。

普通 REST 看板/列表接口走 `PmsController`（`GET /api/rooms`、`/api/orders`），与 AI 无关。

### 工具定义是路由的关键

`Ai/PmsTools.cs` 暴露给 LLM 的两个工具（`QueryOrders`、`UpdateRoomStatus`）。方法和参数上的 `[Description]` 特性会原样发给大模型，**写得越清楚路由越准**——调整 AI 行为时优先改这些描述和 `ChatSessionStore` 里的 system prompt，而不是加代码。

### 中文枚举贯穿全栈

`RoomStatus`（可售/已占用/维修中/清扫中/锁房）和 `OrderStatus`（已确认/已入住/已退房/已取消）是中文枚举成员，故意如此：枚举值同时用作 AI 工具的参数取值，避免来回翻译。`UpdateAsync` 用 `Enum.TryParse` 把模型给的中文字符串直接转枚举。改动状态集合时，枚举、工具 `[Description]`、错误提示文案三处要一起改。

### 房态状态机

合法性校验集中在 `RoomStatusService.UpdateAsync`。目前唯一硬规则：**已占用的房间不能直接置为可售**（需先退房）。新增流转规则就加在这里，每次成功修改都会写一条 `AuditLog`（操作人当前写死 `"AI助手"`）。

### 会话记忆

`ChatSessionStore` 是按 `sessionId` 的内存字典（`ConcurrentDictionary`），首次创建时注入 system prompt。前端 `sessionId` 在 store 初始化时随机生成、整个页面生命周期不变。

## 关键约束与坑

- **思考模型 + 多轮工具调用冲突**：Kimi K2.6 等默认开思考的模型，要求每条带工具调用的 assistant 消息携带 `reasoning_content`，但 `Microsoft.Extensions.AI` 回灌历史时会丢这个字段，导致 HTTP 400「reasoning_content is missing」。解法是 `DisableThinkingPolicy`（`Ai/DisableThinkingPolicy.cs`）——给 `/chat/completions` 请求体注入 `{"thinking":{"type":"disabled"}}`，由 `Llm:DisableThinking` 开关控制。仅对支持该字段的服务启用。
- **写操作触发前端刷新**：前端靠 `chat` store 的 `dataVersion` 计数器驱动看板刷新。判断「写操作」的逻辑是字符串硬匹配工具名 `UpdateRoomStatus`（见 `stores/chat.ts`）——新增写工具时记得同步这里，否则看板不会自动刷新。
- **CORS / 代理**：后端在 `Program.cs` 只放行 `http://localhost:5173`；前端 Vite 把 `/api` 代理到 `http://localhost:5080`。改端口需两处同步。
- **ApiKey 只走环境变量 `Llm__ApiKey`**（.NET 自动映射为配置 `Llm:ApiKey`），`appsettings.json` 里**不再保留密钥**，缺失时 `Program.cs` 会抛出带指引的异常。BaseUrl/Model/DisableThinking 仍留在 `appsettings.json`。

## 从演示到生产的已知改造点

内存库 → Npgsql/Pomelo.MySql + 迁移；操作人写死 → 接登录取真实操作人；写操作自动执行 → 加二次确认（工具返回 pending，前端弹确认）；会话内存 → Redis；`/api/chat` 加限流控 token 成本。
