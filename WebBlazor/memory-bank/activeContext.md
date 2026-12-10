# Active Context

## 架构文档位置

`WebBlazor/memory-bank/`（已从仓库根目录迁入）

## 缓存

已实现 `ComicCatalogCache` + SessionStorage 24h 漫画 Key。  
目录回退、章节切换优先读 L1/L2，详见 [cacheArchitecture.md](./cacheArchitecture.md)。

## 合并状态

- ToolsApi → WebBlazor Host
- SQLite → `Data/SqliteDatabase.db`
- 阅读页：上一话/下一话/目录

## 待优化

- JWT 过期 1 分钟
- Server 管理页直连 SqlSugar
- WASM 剥离 BLL 减小体积
