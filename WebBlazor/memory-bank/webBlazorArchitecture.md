# WebBlazor Architecture

> 路径：`WebBlazor/` · ToolsApi 已合并 · 详见 [cacheArchitecture.md](./cacheArchitecture.md)

## 结构

```
WebBlazor/
├── WebBlazor/                 Host (:5169)
│   ├── Program.cs
│   ├── Components/            Server 页面 (Login, 管理)
│   ├── Controllers/             REST API
│   ├── Hubs/ComicImagesHub
│   └── Middleware/
├── WebBlazor.Shared/          轻量共享层（DTO/VM/IStorage/Request/SkiaCanvas，无重依赖）
├── WebBlazor.Client/          WASM（只引用 Shared）
│   ├── Program.cs
│   ├── Pages/Comic/
│   ├── Services/
│   │   ├── ComicCatalogCache.cs   ← 目录内存缓存
│   │   └── BrowserOriginHandler.cs
│   └── Compoents/
└── memory-bank/
```

## 路由（WASM）

| 路由 | 页面 |
|------|------|
| `/`, `/comic/search_comic` | SearchComic |
| `/comic/{ComicId}` | ShowComic（目录） |
| `/comic/chapter_images/{ComicId}/{ChapterId}` | SeeComicImages |

## 路由（Server）

| 路由 | 页面 |
|------|------|
| `/user/login` | Login → POST `/api/user/login` |
| `/user/change_password` | ChangePassword |
| `/update_user_manage_map` | UpdateUserManageMap |

## API 摘要

- User：`/api/user/login|logout|update_passdata|createtable_...`
- Comic：`/comics`、`/chaptes`、`/GetChapterImgScriptParamAsync`、`/comic/chapter_image`、`/manga/*`
- Hub：`/comicHub`

## DI（WASM 要点）

| 服务 | 生命周期 |
|------|----------|
| ComicCatalogCache | Singleton |
| RequestService | Transient |
| IStorage (StorageSession) | Singleton |

## 缓存与页面协作

ShowComic 优先 `CatalogCache.TryGet`；未命中则 Session → API。  
SeeComicImages 章节导航用 `TryGetChapters`，避免重复 `/chaptes`。  
完整流程见 **[cacheArchitecture.md](./cacheArchitecture.md)**。

## 开发注意

- HttpClient 基址用 `NavigationManager`，不用 `HostEnvironment.BaseAddress`
- 构建前停止运行中的 WebBlazor（锁定 bin/obj）
- 默认用户：`wyl` / `123456`
