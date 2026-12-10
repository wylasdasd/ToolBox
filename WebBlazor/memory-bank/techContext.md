# Tech Context — WebBlazor

## 栈

.NET 8 · Blazor Auto (Server+WASM) · SqlSugar · SQLite · JWT · Serilog · SignalR · SkiaSharp(WASM)

## Core 依赖

`BLL` · `Tools` · `BlazorHelps` · `ViewModel`

## 数据库

`Data/SqliteDatabase.db`（`SqliteConfig.SetDatabasePath` 于 Host 启动时设置）

## 配置

`WebBlazor/appsettings.json`：`Application:BaseUrl`、`Jwt:*`

## 缓存相关

- Session：`Blazored.SessionStorage` → `StorageSession`
- 内存：`ComicCatalogCache`（WASM Singleton）

见 [cacheArchitecture.md](./cacheArchitecture.md)。
