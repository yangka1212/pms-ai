using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI;
using PmsAi.Api.Ai;
using PmsAi.Api.Data;
using PmsAi.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- 控制器（MVC）----
builder.Services.AddControllers();

// ---- 数据库（内存库 + 种子数据，零配置）----
builder.Services.AddDbContext<PmsDbContext>(o => o.UseInMemoryDatabase("pms"));

// ---- 业务服务 ----
builder.Services.AddScoped<RoomStatusService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<PmsTools>();
builder.Services.AddSingleton<ChatSessionStore>();

// ---- LLM：OpenAI 兼容协议（通义/智谱/OpenAI/本地 vLLM 等都可）----
var llm = builder.Configuration.GetSection("Llm");
var apiKey = llm["ApiKey"]
    ?? throw new InvalidOperationException(
        "未找到 LLM ApiKey。请设置环境变量 Llm__ApiKey（如 setx Llm__ApiKey \"sk-xxxx\"），不要写进 appsettings.json。");
var baseUrl = llm["BaseUrl"]!;
var model = llm["Model"]!;

var openAiOptions = new OpenAIClientOptions { Endpoint = new Uri(baseUrl) };

// 思考模型（如 Kimi K2.6）默认开思考，会和多轮工具调用冲突（reasoning_content 缺失）。
// 打开 Llm:DisableThinking 即在请求体注入 {"thinking":{"type":"disabled"}} 关闭思考。
if (llm.GetValue<bool>("DisableThinking"))
    openAiOptions.AddPolicy(new DisableThinkingPolicy(), PipelinePosition.PerCall);

var openAiClient = new OpenAIClient(new ApiKeyCredential(apiKey), openAiOptions);

builder.Services.AddChatClient(
    openAiClient.GetChatClient(model)
        .AsIChatClient()
        .AsBuilder()
        .UseFunctionInvocation()   // 自动处理工具调用循环
        .Build());

// ---- CORS：放行前端 dev server ----
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// 灌种子数据
using (var scope = app.Services.CreateScope())
    DbSeeder.Seed(scope.ServiceProvider.GetRequiredService<PmsDbContext>());

app.UseCors();

app.MapControllers();
app.MapGet("/", () => "PMS AI 助手后端已启动。POST /api/chat 对话，GET /api/rooms、/api/orders 查询。");

app.Run();
