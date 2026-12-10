# Memory Bank — WebBlazor

本目录位于 `WebBlazor/memory-bank/`，专供 WebBlazor 子项目的 AI / 开发者上下文。

**Agent 入口**：先看上级目录 [`../AGENTS.md`](../AGENTS.md)。

## 文档索引

| 文件 | 内容 |
|------|------|
| [projectbrief.md](./projectbrief.md) | 项目目标与职责 |
| [techContext.md](./techContext.md) | 技术栈、依赖、配置 |
| [systemPatterns.md](./systemPatterns.md) | 架构模式与约定 |
| [webBlazorArchitecture.md](./webBlazorArchitecture.md) | 完整架构（Host/Client/API/路由） |
| [hybridRenderMode.md](./hybridRenderMode.md) | **混合模式：WASM/Server 关系、Circuit、跨边界通信、Loading** |
| [cacheArchitecture.md](./cacheArchitecture.md) | **缓存分层与读写流程** |
| [activeContext.md](./activeContext.md) | 当前状态 |
| [progress.md](./progress.md) | 已完成 / 待办 |

## 快速定位

- Host：`../WebBlazor/Program.cs`
- WASM Client：`../WebBlazor.Client/Program.cs`
- 内存缓存：`../WebBlazor.Client/Services/ComicCatalogCache.cs`
- 漫画页：`../WebBlazor.Client/Pages/Comic/`
