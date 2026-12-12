# AGENTS.md — WebBlazor

本文件供 AI Agent / 开发者快速理解 **WebBlazor** 子项目并安全修改代码。详细设计见 [`memory-bank/`](./memory-bank/)。

## 项目是什么

Blazor **Auto** 应用（Interactive Server + WASM），**单进程** 同时提供：

- 漫画搜索、目录、阅读、收藏（WASM 为主）
- 用户登录/管理（Server 为主）
- 内嵌 REST API + SignalR（原 ToolsApi 已合并，**无独立 ToolsApi 项目**）

默认地址：`http://localhost:5169`

## 仓库位置

```
ToolBox/
├── Core/                          BLL、Tools、BlazorHelps、ViewModel（WebBlazor 专用）
├── WebBlazor/                     ← 你在这里
│   ├── WebBlazor/                 ASP.NET Core Host
│   ├── WebBlazor.Client/          WASM 程序集（只引用 WebBlazor.Shared）
│   ├── WebBlazor.Shared/          轻量共享层：DTO/VM/IStorage/Request/SkiaCanvas
│   ├── memory-bank/               架构与缓存文档
│   └── AGENTS.md                  本文件
└── Data/SqliteDatabase.db         WebBlazor 专用 SQLite（Host 启动时 InitDB）
```

解决方案：仓库根目录 `ToolBox.slnx`（全量构建）；只构建本子应用用 `dotnet build WebBlazor/WebBlazor/WebBlazor.csproj`。

## 必读文档（按优先级）

| 顺序 | 文档 | 何时读 |
|------|------|--------|
| 1 | [memory-bank/webBlazorArchitecture.md](./memory-bank/webBlazorArchitecture.md) | 改路由、API、DI、页面分工 |
| 2 | [memory-bank/cacheArchitecture.md](./memory-bank/cacheArchitecture.md) | 改漫画目录/阅读/缓存逻辑 |
| 3 | [memory-bank/systemPatterns.md](./memory-bank/systemPatterns.md) | HTTP、Antiforgery、渲染模式约定 |
| 4 | [memory-bank/hybridRenderMode.md](./memory-bank/hybridRenderMode.md) | WASM/Server 关系、Circuit、跨边界通信、Loading |
| 5 | [memory-bank/activeContext.md](./memory-bank/activeContext.md) | 当前已知问题与待办 |

## 构建与运行

```powershell
# 构建本子应用（全量：dotnet build ToolBox.slnx）
dotnet build WebBlazor/WebBlazor/WebBlazor.csproj

# 运行（先停止 VS 里正在跑的实例，否则 bin/obj 被锁）
dotnet run --project WebBlazor/WebBlazor/WebBlazor.csproj

# Swagger（Development）
# http://localhost:5169/swagger
```

WASM 原生构建需 workload：`wasm-tools`（`WebBlazor.Client` 中 `WasmBuildNative=true`）。

## 架构要点（Agent 勿违反）

### 1. 单 Host，API 同源

- 客户端 `HttpClient` 的 BaseAddress = `NavigationManager.BaseUri`（WASM 还有 `BrowserOriginHandler`）
- **禁止** 硬编码 `:5041` 或单独 ToolsApi 端口
- API 路径用相对路径（如 `manga/get_collect_manga`），由 `Tools.Web.Request.BuildRequestPath` 拼接

### 2. Blazor 路由 vs API 路由

- 登录/改密入口：顶栏账户菜单（`/` 或搜索页带 `?login=1` 自动展开），已无独立登录页与改密页
- 登录 API：`/api/user/login`（**必须** `/api` 前缀，避免 AmbiguousMatchException）

新增 API 时：检查是否已有同路径 `@page`。

### 3. 渲染模式

| 模式 | 目录 | 示例 |
|------|------|------|
| WASM | `WebBlazor.Client/Pages/` | SearchComic、ShowComic、SeeComicImages |
| Server | `WebBlazor/Components/Pages/` | UpdateUserManageMap、DatabaseBackup（登录/改密在顶栏账户菜单） |

改漫画功能 → 优先改 **Client**；改登录/管理 → **Host Components**。

### 4. 缓存（漫画目录）

双层缓存，**改目录/阅读流程时必须遵守**：

```
L1 ComicCatalogCache (Singleton)  →  同会话内目录回退 0 API
L2 IStorage / SessionStorage      →  漫画数据 24h（ComicCatalogCache.StorageExpiry）
L3 REST API                       →  仅 L1/L2 未命中
```

- Key 统一用 `ComicCatalogCache.MangaKey(id)` / `ChaptersKey(id)` / `CanCollectKey(id)`（后者为 bool，24h）
- ShowComic：`CatalogCache.TryGet` 优先
- SeeComicImages：`TryGetChapters` 优先，**不要**每话都 GET `/chaptes`
- 写入 Session 时漫画相关用 **24h** 过期 overload

详见 [cacheArchitecture.md](./memory-bank/cacheArchitecture.md)。

### 5. API Controller

- 继承 `ApiControllerBase`（含 `[IgnoreAntiforgeryToken]`）
- 全局异常：`GlobalExceptionHandler` → ProblemDetails JSON

### 6. 数据库

- 唯一库：`Data/SqliteDatabase.db`（仓库根目录）
- Host `Program.cs` 里 `SqliteConfig.SetDatabasePath`，**不要** 回到各项目 bin 目录各一份库
- Server 管理页仍有直连 `SqlSugarClient`（历史代码，新功能优先走 API）

## 常用文件速查

| 用途 | 路径 |
|------|------|
| Host 启动 | `WebBlazor/WebBlazor/Program.cs` |
| WASM 启动 / DI | `WebBlazor.Client/Program.cs` |
| 漫画 API | `WebBlazor/WebBlazor/Controllers/ComicController.cs` |
| 用户 API | `WebBlazor/WebBlazor/Controllers/UserController.cs` |
| IP 日志 API | `WebBlazor/WebBlazor/Controllers/IpAccessLogController.cs`（Admin） |
| HTTP 封装 | `Core/Tools/Web/Request.cs` |
| 带 Token 的请求 | `Core/BlazorHelps/Service/RequestService.cs` |
| 目录内存缓存 | `WebBlazor.Client/Services/ComicCatalogCache.cs` |
| WASM 请求 origin | `WebBlazor.Client/Services/BrowserOriginHandler.cs` |
| 搜索页 | `WebBlazor.Client/Pages/Comic/SearchComic.razor` |
| 目录页 | `WebBlazor.Client/Pages/Comic/ShowComic.razor` |
| 阅读页 | `WebBlazor.Client/Pages/Comic/SeeComicImages.razor` |
| 配置 | `WebBlazor/WebBlazor/appsettings.json` |

## 修改时的默认原则

1. **最小 diff**：只改与任务相关的 WebBlazor 文件，不动 ToolBox 原有项目除非必要。
2. **匹配现有风格**：命名、`Request.NewGetAsync` / `NewPost`、ReactiveUI VM、`_Imports.razor` 注入方式。
3. **不恢复 ToolsApi**：API 只放在 `WebBlazor/Controllers/`。
4. **WASM HttpClient**：不用 `Uri.TryCreate(path, Absolute)` 解析以 `/` 开头的 API 路径（Windows 会变成 `file:///`）。
5. **out 参数**：C# 属性不能作 `out` 参数，先用局部变量再赋值。
6. **构建**：改完尝试 `dotnet build WebBlazor/WebBlazor/WebBlazor.csproj`；文件被锁则提示用户停止调试。

## 不要做的事

- 不要新建独立 ToolsApi 或第二套 SQLite 路径
- 不要给 Blazor 页面和 API 使用相同 POST 路径（如 `/user/login`）
- 不要在 WASM `Program.cs` 里仅用 `HostEnvironment.BaseAddress` 设 HttpClient
- 不要硬编码 `Comic?{id}` 字符串，用 `ComicCatalogCache` 的 Key 方法
- 不要未经用户要求提交 git commit / 大范围重构 WASM Client 的 BLL 引用

## 测试清单（手动）

改漫画流程后建议验证：

1. 搜索 → 进目录 → 进阅读 → **上一话/下一话**
2. 阅读页点 **目录** → Network 无重复 `/chaptes`、`/exist_manga`
3. 顶栏账户菜单登录 → POST `/api/user/login` 返回 200
4. F5 后目录仍能从 Session 加载

默认账号：`wyl` / `123456`

## 依赖 Core 项目

| 项目 | WebBlazor 中的用途 |
|------|-------------------|
| `Core/BLL` | 实体、UserInDB、ComicBLL、DTO |
| `Core/Tools` | Request、SqliteConfig、UseWebSpider |
| `Core/BlazorHelps` | IStorage、RequestService、Layout、ComponentBase |
| `Core/ViewModel` | SearchComicViewModel、DisplayChapterVM（仅 Host） |
| `WebBlazor.Shared` | WASM + Server 渲染的 Client 组件共用的轻量层 |

WASM Client 已**不引用** BLL/ViewModel/BlazorHelps/Tools，改为引用轻量 `WebBlazor/WebBlazor.Shared`（DTO、VM、IStorage/RequestService、SkiaCanvas 辅助）。
Host 仍用 BLL/ViewModel/Tools，并为 Server 渲染的 Client 组件额外注册 Shared 服务。
`SIMSUN.TTC` 已改为 Client `wwwroot/fonts/` 下的按需静态资源（仅图表页下载），不再是嵌入资源。

WASM 构建注意：.NET 11 + SkiaSharp 3.x 原生资产存在异常处理指令不匹配。
已升级到 SkiaSharp **4.159.0**（Client/Shared/Tools 一致），并移除 `WasmEnableExceptionHandling` 覆盖；
`/charts`、`/BaseCavean` 已在浏览器验证 0 控制台错误。
若换包后仍报 native/managed 版本不匹配，删除 `WebBlazor.Client/obj/Debug/net11.0/webcil` 后重新构建
（旧 webcil 程序集会残留 3.119）。

## 更新文档

架构或缓存行为变更时，同步更新：

- `memory-bank/webBlazorArchitecture.md` 或 `cacheArchitecture.md`
- `memory-bank/activeContext.md` / `progress.md`
- 本文件（若 Agent 约定有变）

## 界面样式

- 全局设计变量与基础控件样式在 `WebBlazor/wwwroot/css/app.css`（含暗色模式与窄屏侧栏抽屉）。
- 漫画卡片/章节/阅读器样式在 `WebBlazor.Client/wwwroot/css/comic.css`（追加段以 `--comic-*` 变量为主）。
- 侧栏与导航在 `WebBlazor.Client/Layout/*.razor.css`；登录/改密卡片在 `WebBlazor/Components/Pages/BLL/*.razor.css`。
- 首屏 loading 在 `WebBlazor/wwwroot/css/loading.css`，并有 `js/boot-bridge.js` 的 8 秒兜底关闭。
- 搜索控件在顶栏 `WebBlazor.Client/Compoents/TopSearchBox.razor`，跳转到 `/comic/search_comic?q=...`；
  搜索页从 query 读取关键词，页面内不再放搜索框。
- 主题设置：顶栏「自动/浅色/深色」由 `wwwroot/js/theme.js` 写入 localStorage（`app-theme`）并切换
  `document.documentElement[data-theme]`；CSS 同时支持该属性与系统 `prefers-color-scheme`。
