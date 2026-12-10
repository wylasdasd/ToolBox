# System Patterns — WebBlazor

## 单进程 Host + API

UI 与 API 同源 `:5169`。用户 API 用 `/api/user/*` 避免与 Blazor 页面路由冲突。

## 双渲染

- **WASM**：搜索、目录、阅读、图表
- **Server**：登录、改密、管理

WASM 与 Server **两套运行时**，不能跨边界 `@bind`；Circuit 仅 Server 有。  
通信方式、BootBridge、首屏 Loading 坑见 **[hybridRenderMode.md](./hybridRenderMode.md)**。

## HTTP

- `RequestService` + `BuildRequestPath`（避免 `/path` 被解析成 `file:///`）
- WASM：`BrowserOriginHandler` + `NavigationManager.BaseUri`
- API Controller：`[IgnoreAntiforgeryToken]`

## 缓存

**双层缓存**详见 [cacheArchitecture.md](./cacheArchitecture.md)：

1. `ComicCatalogCache`（内存，目录快照）
2. `IStorage` / SessionStorage（持久 24h 漫画数据）

## 数据流（漫画）

```
SearchComic → Session[Manga] → ShowComic → Session/Catalog[Chapters]
  → SeeComicImages → API(图片参数) → 代理图片
```
