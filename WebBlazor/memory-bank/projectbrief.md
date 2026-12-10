# Project Brief — WebBlazor

WebBlazor 是 ToolBox 仓库中的独立子应用：漫画搜索/阅读/收藏 + 用户登录 + 内嵌 REST API。

## 位置

```
WebBlazor/
├── WebBlazor/          Host
├── WebBlazor.Client/   WASM
└── memory-bank/        本文档目录
```

## 运行

```bash
dotnet run --project WebBlazor/WebBlazor/WebBlazor.csproj
# http://localhost:5169
```

## 文档

详见 [webBlazorArchitecture.md](./webBlazorArchitecture.md)、[cacheArchitecture.md](./cacheArchitecture.md)。
