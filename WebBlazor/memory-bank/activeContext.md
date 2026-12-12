# Active Context

## 架构文档位置

`WebBlazor/memory-bank/`（已从仓库根目录迁入）

## 缓存

已实现 `ComicCatalogCache` + SessionStorage 24h 漫画 Key。  
目录回退、章节切换优先读 L1/L2，详见 [cacheArchitecture.md](./cacheArchitecture.md)。

`CanCollect` 也已写入 L2（`ComicCatalogCache.CanCollectKey(id)`，24h），F5 后目录不再发 `/exist_manga`；
仅对 200/404 作答复时写入，网络或服务端错误不缓存。

## 合并状态

- ToolsApi → WebBlazor Host
- SQLite → `Data/SqliteDatabase.db`
- 阅读页：上一话/下一话/目录
- Server 管理页 IP 日志已改走 `/api/ip-access-log/*`，Controller 带 `[Authorize(Roles = "Admin")]`
- `SIMSUN.TTC` 已从 WASM 主程序集移出为按需静态资源（`wwwroot/fonts/`），仅图表页下载

## JWT

实际有效期为 **30 分钟**（`appsettings.json` 的 `Jwt:ExpireMinutes`，代码 fallback 同为 30）。
旧文档的「过期 1 分钟」是过时待办，不是现状；服务端未改 `ClockSkew`，默认仍有 5 分钟宽限，
且没有 refresh token / 登出黑名单。若确需缩短到 1 分钟，必须同时补续期机制。

## WASM 依赖切断（已完成）

`WebBlazor.Client` 只引用 `WebBlazor.Shared`，不再引用 BLL/ViewModel/BlazorHelps/Tools。
Shared 包含轻量 DTO、VM、`IStorage`/`RequestService`/`UnauthorizedRedirectHandler`、SkiaCanvas 辅助、
`MyReactiveComponentBase`（仍由 Rougamo 兜底异常）。Host 仍用 BLL/ViewModel/Tools，
并额外注册 Shared 的 `UserBS`/`LayoutVM`/`IStorage`/`RequestService`/`IUnauthorizedHandler`
以支撑 Server 渲染的 Client 组件（如 DisplayUserIcon）。

## 待优化

- SessionStorage 中旧 `StorageItem<T>` 的命名空间已变化：若 24h 缓存反序列化失败，需清理浏览器会话数据（未做版本化 Key）。
