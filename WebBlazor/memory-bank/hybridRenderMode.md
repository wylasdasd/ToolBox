# 混合渲染模式：WASM、Server、Circuit 与通信

> 路径：`WebBlazor/` · Blazor **Auto**（Interactive Server + Interactive WebAssembly 同页共存）

本文档说明本项目中 **WASM 与 Server 各自是什么、如何协作、能否直接通信**，以及改 Loading / 首屏体验时常见的坑。

---

## 1. 一张图看整体

```
浏览器
├── 静态 HTML（App.razor 壳：head、Routes 占位、script）
├── blazor.web.js
│   ├── Interactive Server 分支 → SignalR Circuit → 服务端执行 Razor/C#
│   └── Interactive WASM 分支   → 下载 dotnet.wasm → 浏览器内执行 Razor/C#
└── 共享：同源 HTTP API、静态资源、部分 JS

ASP.NET Core Host (:5169)
├── MapRazorComponents<App>()
├── Controllers（/api/*）
├── ComicImagesHub（/comicHub）
└── Server Circuit 生命周期（MyCircuitHandler）
```

**核心结论**：WASM 与 Server 是 **两个独立的 .NET 运行时 + 两套 DI 容器**。它们渲染在同一 DOM 里，但 **不能** 像同一个 Blazor 应用那样共享组件状态或 `@bind`。

---

## 2. 本项目的分工

| 侧 | 程序集 | 典型页面/组件 | `@rendermode` |
|----|--------|---------------|---------------|
| **Server** | `WebBlazor` | Login、ChangePassword、BootBridge、Server Loading | `InteractiveServer` |
| **WASM** | `WebBlazor.Client` | SearchComic、ShowComic、SeeComicImages、Charts | `InteractiveWebAssembly` |
| **壳** | `WebBlazor` | `App.razor`、`Routes.razor` | 无（静态 SSR 输出 HTML 骨架） |

注册入口（`WebBlazor/Program.cs`）：

```csharp
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddInteractiveServerComponents(...);

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Client._Imports).Assembly);
```

---

## 3. Circuit（电路）是什么

**Circuit 只存在于 Interactive Server**，不适用于 WASM。

- 浏览器通过 **SignalR** 与服务器保持长连接。
- 用户在 Server 组件上的点击、输入，事件经 Circuit 发回服务器，服务器改 UI 后再把 diff 推回浏览器。
- 每个浏览器标签页通常对应一个 `Circuit`（有唯一 `circuit.Id`）。

本项目在 `MyCircuitHandler`（`Middleware/FirstVisitIpLoggerMiddleware.cs`）里监听：

| 回调 | 含义 |
|------|------|
| `OnCircuitOpenedAsync` | 新 Server 会话建立 |
| `OnCircuitClosedAsync` | 标签关闭 / 断线 |
| `OnConnectionUpAsync` / `OnConnectionDownAsync` | 连接恢复 / 中断 |

**WASM 没有 Circuit**：组件逻辑在浏览器里的 WebAssembly 运行时执行，只通过 HTTP/WebSocket 调后端 API，不走 Server 的 SignalR 电路。

### 常见误解

| 误解 | 事实 |
|------|------|
| 「F5 后整个站都是 Server」 | 同一 URL 上 **Server 区** 和 **WASM 区** 可以并存（如 MainLayout 里 Server 的 `Test`/BootBridge + WASM 的漫画页） |
| 「改 Server 的 `@bind` 能关 WASM 的 Loading」 | 不行，两套状态隔离 |
| 「Circuit 断了 WASM 也不工作」 | WASM 独立；只有 **Server 组件** 会显示重连 UI |

---

## 4. WASM 与 Server 的关系

### 4.1 相同点

- 共用 **同一套 Razor 组件语法** 和 **同一 Host 进程** 提供的 API。
- 路由由 `Routes.razor` 统一分发，可按页面选择 render mode。
- 浏览器里最终是 **一棵 DOM**，Server 与 WASM 渲染的节点可以相邻（例如 Layout 里既有 Server 子树也有 WASM 子树）。

### 4.2 不同点

| 维度 | Interactive Server | Interactive WebAssembly |
|------|-------------------|-------------------------|
| 代码执行位置 | 服务器 | 浏览器 |
| 连接 | SignalR Circuit | 无（首次下载 wasm + 之后 HTTP） |
| DI / 服务生命周期 | `AddScoped` 按 Circuit | Singleton / 浏览器内 Scoped |
| 直接访问 SqlSugar、HttpContext | 可以（Server 项目内） | 不可以，只能调 API |
| 首屏 | 可先 SSR 占位，再连 Circuit | 需下载运行时，通常较慢 |
| 本项目的 `prerender` | 管理页多为 `prerender: false` | 漫画页多为 `prerender: false` |

### 4.3 不能做的事

- **跨边界 `@bind`**：Server 上的 `IsLoading` 与 WASM 上的 `IsLoading` 不是同一个变量。
- **跨边界直接调 C# 方法**：WASM 里的 `@inject UserBS` 与 Server 里的 `@inject UserBS` 是不同实例、不同进程侧。
- **用 JS 直接 `removeChild` Server 管理的 DOM**：Server Circuit 仍认为节点存在 → 再渲染时可能 `removeChild` 报错（旧版 `Test.razor` 删 `#server_loading` 的问题）。

---

## 5. 混合模式下的通信方式（本项目）

| 方式 | 方向 | 用途 | 示例 |
|------|------|------|------|
| **REST API** | WASM/浏览器 → Host | 业务数据 | `RequestService` → `/api/user/*`、`/comics`、`/chaptes` |
| **SignalR Hub** | 双向 | 漫画图片推送 | `ComicImagesHub` `/comicHub` |
| **SessionStorage / LocalStorage** | 浏览器内 | 漫画列表、目录缓存 | `IStorage` / `ComicCatalogCache`（WASM 侧） |
| **JS 桥 + DotNetObjectReference** | WASM → JS → **Server** | 首屏 Boot 通知 | `boot-bridge.js` + `BootBridge.razor` + `Test.razor` |
| **共享静态 JS** | 任意 → JS | 工具函数 | `comic.js`、`loading-trace.js` |

### 5.1 BootBridge 模式（WASM 通知 Server 关 Loading）

```
F5 首屏
  App.razor（静态壳）
    Routes → MainLayout（WASM）→ Test.razor
    BootBridge.razor（Interactive Server）
      └─ Server Loading（showLoading = true）

1. BootBridge OnAfterRender → bootBridge.register(DotNetObjectReference)
2. WASM Test 首渲 → bootBridge.notifyWasmReady("Test-wasm")
3. JS invokeMethodAsync → Server BootBridge.OnWasmReady
4. showLoading = false → Server Loading 条件渲染消失（勿 JS 硬删 DOM）
```

相关文件：

- `WebBlazor/wwwroot/js/boot-bridge.js`
- `WebBlazor/Components/Compoents/BootBridge.razor`
- `WebBlazor/Components/Compoents/Loading.razor`（Server）
- `WebBlazor.Client/Compoents/Test.razor`（WASM）
- `WebBlazor.Client/Compoents/Loading.razor`（WASM 页面级）

**注意**：`notifyWasmReady` 只能调到 **已 register 的 Server 组件**；若 WASM 先于 Server 注册，JS 会 `_pending`，等 register 后再补发。

---

## 6. Loading 分层（避免改错层）

| 层 | 组件 | 何时显示 | 谁关 |
|----|------|----------|------|
| **首屏 Boot** | Server `Loading`（BootBridge） | 仅整页 F5，WASM 未就绪 | BootBridge `OnWasmReady` |
| **页面级** | Client `Loading` | 某 WASM 页请求 API | 该页 `IsLoading = false` |
| ~~菜单全局~~ | ~~nav-route~~ | 已移除 | 易导致菜单导航卡 Loading |

菜单 SPA 导航 **不应** 再出现首屏 Boot Loading；若卡住，优先查 **页面级** Client Loading 是否 `finally` 里未关。


**Interactive Server 组件要等 Circuit 连上后才会真正渲染/更新。** 在此之前：

- `App.razor` 的 `<body>` 里可能只有占位或空白；
- WASM 侧已在下载、MainLayout 已在渲染；
- 用户感觉「首屏 Loading 根本没有」。

原先写在 `App.razor` 里的 `<Loading IsLoading="true" />` 若 **没有** render mode，属于静态 SSR，HTML 会立刻进首包，所以 **看起来** 是生效的。

### 推荐做法（按需求选）

1. **要 F5 立刻看到遮罩**：在 `App.razor` 写 **纯静态 HTML**（不依赖 Circuit），WASM 就绪后由 BootBridge/JS **加 class 隐藏**，而不是 Server 条件渲染从无到有。
2. **要 Blazor 管状态**：BootBridge 保留，但接受「略晚于静态 HTML 出现」；或给 Loading 单独用 **Static SSR**（无 Interactive）仅负责首屏，BootBridge 只负责关。
3. **切勿** 在 WASM 里 JS `remove()` Server 管理的 `#server_loading`。

---

## 8. 改代码时的检查清单

- [ ] 改的是 Server 还是 WASM 程序集？DI 注册在哪一侧？
- [ ] 组件有没有 `@rendermode`？是否依赖 Circuit 才显示？
- [ ] 是否需要跨边界通知？→ API 或 JS 桥，不要 `@bind` 跨边界。
- [ ] Loading 关了吗？Server 用状态绑定，WASM 用 `try/finally`。
- [ ] F5 与菜单导航是否分开测？Boot Loading 只应出现在 F5。

---

## 9. 相关文档

- [webBlazorArchitecture.md](./webBlazorArchitecture.md) — 路由、API、DI
- [systemPatterns.md](./systemPatterns.md) — HTTP、双渲染约定
- [../AGENTS.md](../AGENTS.md) — Agent 入口
