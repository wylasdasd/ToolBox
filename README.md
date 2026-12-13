# ToolBox

<img width="1865" height="1288" alt="image" src="https://github.com/user-attachments/assets/16b27dc7-36a1-4a92-b0bd-2ef2b6f54331" />

基于 .NET MAUI Blazor 的本地开发工具箱，目标是把日常高频小工具集中到一个应用里，减少开发过程中的上下文切换。

2026-06 起支持 **Blazor Web App** 浏览器访问：文本/计算/部分网络工具可在 Web 使用；桌面专属能力（AI、OCR、C# Runner 等）仍仅在 MAUI 提供。

## 主要功能

- C# Runner：运行 C# 代码片段并查看输出（MAUI）
- 网络工具：请求转 cURL、Socket 测试（Socket 仅 MAUI）
- 计算工具：位运算、结构体布局、常用转换（进制、格式、颜色等）
- 文本工具：文本整理、正则、Base64、URL、JWT、时间戳、JSON、UUID、Diff、SVG 预览、剪贴板序列等
- AI / OCR / 目录同步等（MAUI）

## 项目结构

```
ToolBox/              MAUI Blazor Hybrid 应用（已从解决方案移除，仅保留源码）
ToolBox.Shared/       共享 Razor 页面、ViewModel、服务接口
ToolBox.Web/          Blazor Web App 宿主（SSR 壳）
ToolBox.Web.Client/   WASM 客户端、Web 路由/布局、浏览器服务
ToolBox.Tools/        可复用工具 Service 层（VM 与 MCP 共用）
ToolBox.Mcp/          本地 stdio MCP Server（Agent 小工具，约 33 个 Tool）
CommonHelp/           共享工具类库
TestCommonHelp/       CommonHelp 单元测试
WebBlazor/            独立子应用：Blazor Auto（漫画/用户/图表），自带 Host + WASM Client
Core/                 WebBlazor 专用类库（Tools / BlazorHelps / BLL / ViewModel）
Data/                 WebBlazor 使用的 SQLite 数据与备份
ToolBox.slnx          解决方案入口
```

Shared 组件仍保留 MAUI 与 Web 共用；当前解决方案只含网页端（`ToolBox.Web`、`WebBlazor`），MAUI 壳 `ToolBox/` 已从 `ToolBox.slnx` 移除但源码保留。Web 开放页面由 `ToolNavDefinition`（导航数据源）与 `WebRouteRegistry`（路由白名单）共同维护。

## 开发环境

- .NET SDK 11（与项目 `net11.0-*` 目标框架一致）
- **Docker 部署 Web** 需安装 [Docker Desktop](https://www.docker.com/products/docker-desktop/)（或 Docker Engine + Compose）

## 构建与运行

**Web 本地运行**

```bash
dotnet run --project ToolBox.Web/ToolBox.Web.csproj
```

**Web 发布**

```bash
dotnet publish ToolBox.Web/ToolBox.Web.csproj -c Release -o ./publish/web
```

**Web Docker 部署**（默认 http://localhost:18488）

```powershell
# Windows
.\scripts\deploy-web-docker.ps1
.\scripts\deploy-web-docker.ps1 -Down    # 停止
.\scripts\deploy-web-docker.ps1 -Logs    # 日志
```

```bash
# Linux / macOS
./scripts/deploy-web-docker.sh
./scripts/deploy-web-docker.sh --down
```

也可直接使用 Compose：

```bash
docker compose up -d --build
docker compose down
```

Compose 同时包含 `toolbox-web` 与 `webblazor` 两个服务，端口分别由 `TOOLBOX_WEB_PORT` / `WEBBLAZOR_WEB_PORT` 控制。

**WebBlazor 子应用本地运行**（独立应用，默认 http://localhost:5169，账号 `wyl` / `123456`）

```bash
dotnet run --project WebBlazor/WebBlazor/WebBlazor.csproj
```

详见 `WebBlazor/AGENTS.md` 与 `WebBlazor/memory-bank/`。

相关文件：`Dockerfile`、`docker-compose.yml`、`.dockerignore`。容器内监听 `8080`，宿主机默认映射 `18488`（可通过环境变量 `TOOLBOX_WEB_PORT` 修改）。`ToolBox.Web.csproj` 含 `<RequiresAspNetWebAssets>true</RequiresAspNetWebAssets>`；Docker 构建时 **不要** 对 `dotnet publish` 使用 `--no-restore`，否则 .NET 11 可能缺少 `_framework/blazor.web.js` 导致静态资源 404。

**发布到远程机器（SSH + 镜像搬运，无需镜像仓库）**

本机 Docker Desktop 构建镜像，通过 SSH/SCP 传到远程后启动。前提：远程机器已装 Docker Engine + Compose 插件，放行 `18488` / `8780`，本机可免密 SSH 登录。

```powershell
.\scripts\deploy-remote.ps1 -Server user@192.168.1.50
.\scripts\deploy-remote.ps1 -Server user@host -SshPort 2222 -RemoteDir /srv/toolbox
.\scripts\deploy-remote.ps1 -Server user@host -SkipImages   # 远程镜像已是最新，只重启
.\scripts\deploy-remote.ps1 -Server user@host -Logs
.\scripts\deploy-remote.ps1 -Server user@host -Down
```

脚本会构建两个镜像、`docker save` + `scp` + 远程 `docker load`，再把 `docker-compose.remote.yml` 作为远程的 `docker-compose.yml` 上传并 `docker compose up -d`。远程专用 compose 不含 `build` 段，因此远程不需要源码。WebBlazor 的 SQLite 数据由命名卷持久化，重复部署不会覆盖已有数据。Docker Desktop 本身没有一键发布到任意服务器的按钮，这里用的是它的 `docker` / `docker compose` CLI。

**整个解决方案**

```bash
dotnet build ToolBox.slnx -c Debug
```

## 开发约定

- 命名空间与目录结构保持一致（Shared 根命名空间：`ToolBox`）
- Razor 组件位于 `ToolBox.Shared/Components/**`，命名空间如 `ToolBox.Components.Pages`
- Blazor 组件与对应 ViewModel 必须同目录；ViewModel 文件名以 `VM.cs` 结尾
- 优先复用 `CommonHelp`，避免在业务目录新增零散工具函数
- Shared 页面**不要**加 `@rendermode`（MAUI 不支持）；Web 交互由 `App.razor` 的 `ToolRouter` 统一提供
- Web 专用路由/布局放在 `ToolBox.Web.Client`
- 导航与 Web 路由：`ToolBox.Shared/Components/Layout/ToolNavDefinition.cs` 为单一数据源；`NavMenu.razor` / `WebNavMenu.razor` 为薄包装；`WebRouteRegistry` 从 Web 可见项自动生成，别名路由见 `AdditionalWebRoutes`

## 技术栈

- .NET MAUI + Blazor Hybrid
- Blazor Web App（SSR + Interactive WebAssembly）
- MudBlazor、Blazing.Mvvm
- Roslyn Scripting（C# Runner）
- DiffPlex / BlazorTextDiff（文本对比）

## 文档

- [`AGENTS.md`](AGENTS.md)：Agent / 协作者约定（含 MCP 与 Skill 路由）
- [`ToolBox.Mcp/README.md`](ToolBox.Mcp/README.md)：本地 toolbox MCP 配置与工具列表
- [`.agents/skills/`](.agents/skills/)：MCP 分类 Skill 真源（`.cursor/skills/`、`.cline/skills/` 为副本）
- [`memory-bank/`](memory-bank/)：长期上下文（架构、进度、产品范围）
