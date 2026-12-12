# Progress

## 已完成

- [x] ToolsApi 合并、SQLite 统一
- [x] WASM HttpClient / file:/// 修复
- [x] 章节阅读导航（上一话/下一话）
- [x] **ComicCatalogCache 双层缓存**（内存 + Session 24h）
- [x] memory-bank 置于 `WebBlazor/memory-bank/`
- [x] [cacheArchitecture.md](./cacheArchitecture.md) 缓存架构文档
- [x] JWT 过期配置化（`Jwt:ExpireMinutes`，实际 30 分钟）
- [x] CanCollect 写入 Session，F5 后跳过 exist_manga
- [x] IP 日志管理改走 API + Admin 鉴权（去掉 Server 页 SqlSugar 直连）
- [x] SIMSUN.TTC 改为按需静态资源，删 Host 重复嵌入

## 待办

- [ ] 管理功能统一 API（其余页面已走 API，仅剩通用性整理）
- [x] WASM 剥离 BLL/ViewModel（新建 `WebBlazor.Shared`，Client 不再引用重型链）
- [ ] 浏览器旧 Session 缓存版本化（类型命名空间变更后的兼容处理）
