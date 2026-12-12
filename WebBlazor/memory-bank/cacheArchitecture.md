# Cache Architecture — WebBlazor

> 漫画浏览场景的客户端缓存设计：内存 + SessionStorage 双层，减少目录回退与章节切换时的 API 请求。

## 总览

```
┌─────────────────────────────────────────────────────────────┐
│                     页面 (Razor)                             │
│  SearchComic │ ShowComic │ SeeComicImages │ ComicCard         │
└─────────────┬───────────────────┬───────────────────────────┘
              │ 读/写              │ 读/写
              ▼                   ▼
┌─────────────────────┐   ┌──────────────────────────────────┐
│  L1 内存缓存         │   │  L2 SessionStorage (IStorage)     │
│  ComicCatalogCache   │   │  Blazored SessionStorage          │
│  Singleton (WASM)    │   │  StorageSession 包装 + 过期时间    │
└─────────────────────┘   └──────────────────────────────────┘
              │ 未命中               │ 未命中
              └──────────┬───────────┘
                         ▼
              ┌─────────────────────┐
              │  REST API (同源)     │
              │  /chaptes /manga/... │
              └─────────────────────┘
```

## 两层职责

| 层级 | 实现 | 生命周期 | 用途 |
|------|------|----------|------|
| **L1 内存** | `ComicCatalogCache` | WASM 会话（刷新页面清空） | 目录↔阅读来回切换 **零 API** |
| **L2 Session** | `IStorage` → `StorageSession` | 默认 1h；漫画数据 **24h** | F5 后仍可用，跨标签页共享 |

## Key 命名（`ComicCatalogCache` 静态方法）

| Key | 类型 | 写入方 | 读取方 |
|-----|------|--------|--------|
| `Comic?{comicId}` | `MangaData` | SearchComic | ShowComic |
| `Comic?{comicId}Chapters` | `List<ChapterData>` | ShowComic、ComicCard、SeeComicImages | ShowComic、SeeComicImages |
| `Comic?{comicId}CanCollect` | `bool` | ShowComic（加载/收藏成功后） | ShowComic（L1 未命中时） |
| `manager_user_token` | `string` (JWT) | Login | RequestService |
| `UserBS` | `UserBS` | Login | Layout / DisplayUserIcon |

漫画相关 Key 统一通过 `ComicCatalogCache.MangaKey(id)` / `ChaptersKey(id)` 生成，避免硬编码不一致。

## ComicCatalogCache API

路径：`WebBlazor.Client/Services/ComicCatalogCache.cs`  
注册：`Program.cs` → `AddSingleton<ComicCatalogCache>()`

| 方法 | 说明 |
|------|------|
| `TryGet(comicId, out vm, out canCollect)` | 命中则返回完整目录快照（含收藏状态） |
| `TryGetChapters(comicId)` | 仅取章节列表（阅读页上一话/下一话） |
| `Set(comicId, vm, canCollect)` | 写入/覆盖目录快照 |
| `SetCanCollect(comicId, bool)` | 收藏/取消后更新 |
| `UpdateChapters(comicId, list)` | 章节列表变更时同步 |
| `StorageExpiry` | `24h`，用于 Session 写入 |

## 各页面读写策略

### SearchComic → 进入目录

```
NavigateToComic:
  Save Session: MangaKey(id) ← MangaData (24h)
  Navigate → /comic/{id}
```

### ShowComic（目录页）

```
OnParametersSetAsync:
  1. 同 ComicId 已加载 → 跳过
  2. CatalogCache.TryGet → 命中 → 直接渲染（0 请求）
  3. 未命中:
     - Load Session MangaKey
     - Chapters ← Cache.TryGetChapters ?? Session ?? GET /chaptes/{id}
     - CanCollect ← Cache.TryGet 的 out 参数 ?? Session CanCollectKey ?? GET /manga/exist_manga/{id}（仅 200/404 写 Session 24h）
     - CatalogCache.Set(...)
```

**从阅读页点「目录」**：步骤 2 命中，不请求 `/chaptes` 和 `/exist_manga`。  
**F5 后回目录**：CanCollect 走 Session `CanCollectKey`，同样不发 `/exist_manga`。

### ComicCard

```
OnInitializedAsync:
  扁平化章节 + Prev/AfterChapterId
  Save Session: ChaptersKey (24h)
  CatalogCache.UpdateChapters
```

### SeeComicImages（阅读页）

```
LoadChapterNavigationAsync:
  Chapters ← Cache.TryGetChapters ?? Session ?? GET /chaptes
  （图片本身仍每次 GET GetChapterImgScriptParamAsync + 代理图片，不缓存）

切换上一话/下一话:
  仅变 ChapterId，章节列表走 L1/L2，不重复拉目录 API
```

## 请求次数对比

| 场景 | 无 L1 内存 | 有 L1 + L2 |
|------|-----------|------------|
| 首次打开目录 | `/exist_manga` + 可能 `/chaptes` | 同左 |
| 阅读 → 点目录 | `/exist_manga` + 可能 `/chaptes` | **0** |
| 阅读 → 上一话/下一话 | 可能 `/chaptes` | **0**（有章节缓存时） |
| F5 后回目录 | `/exist_manga` + Session 读章节 | Session 读；仅 `/exist_mama` 可能 1 次 |

## IStorage 实现细节

- **WASM**：`StorageSession` 注册为 Singleton（单页应用内持久）
- **Server**：`StorageSession` 为 Scoped（按电路）
- 每条记录包装为 `StorageItem<T>`，含 `ExpiryTime`
- 漫画数据显式传入 `ComicCatalogCache.StorageExpiry`（24h）
- 其他默认 `StorageSession` 构造参数 **1 小时**

## 未缓存的内容（刻意）

| 数据 | 原因 |
|------|------|
| 章节图片二进制 | 体积大，走 `/comic/chapter_image/` 实时代理 |
| 搜索关键词结果 | 实时性、分页 |
| `GetChapterImgScriptParamAsync` | 含动态解密参数 |

## 扩展建议

- 收藏状态 `CanCollect` 已写入 Session（24h），F5 后跳过 `/exist_manga`
- 搜索页 `SearchComicViewModel` 已是 Singleton，可视为搜索结果的 L1
- Server 管理页数据不走此缓存，直连 SqlSugar

## 相关代码

```
WebBlazor.Client/
├── Services/ComicCatalogCache.cs
├── Pages/Comic/ShowComic.razor      # L1 优先
├── Pages/Comic/SeeComicImages.razor # 章节 L1/L2
├── Pages/Comic/SearchComic.razor    # 写入 Manga
└── Compoents/ComicCard.razor        # 写入 Chapters

Core/BlazorHelps/Service/ShareDataService.cs  # StorageSession
```
