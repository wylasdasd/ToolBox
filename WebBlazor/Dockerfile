# WebBlazor 部署镜像（Blazor Auto + 内嵌 API + SQLite）
# 构建上下文：ToolBox 仓库根目录
#   docker build -f WebBlazor/Dockerfile -t webblazor .
# 运行：
#   docker compose -f WebBlazor/docker-compose.yml up --build -d

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# SkiaSharp WASM 原生链接（Emscripten）需要 python3
RUN apt-get update && apt-get install -y python3 && rm -rf /var/lib/apt/lists/*

# 分层 restore，加快重复构建
COPY Core/Tools/Tools.csproj Core/Tools/
COPY Core/BlazorHelps/BlazorHelps.csproj Core/BlazorHelps/
COPY Core/BLL/BLL.csproj Core/BLL/
COPY Core/ViewModel/ViewModel.csproj Core/ViewModel/
COPY WebBlazor/WebBlazor.Client/WebBlazor.Client.csproj WebBlazor/WebBlazor.Client/
COPY WebBlazor/WebBlazor/WebBlazor.csproj WebBlazor/WebBlazor/

RUN dotnet workload install wasm-tools --skip-manifest-update
RUN dotnet restore WebBlazor/WebBlazor/WebBlazor.csproj

COPY Core/ Core/
COPY WebBlazor/ WebBlazor/
COPY Data/ Data/

WORKDIR /src/WebBlazor/WebBlazor
# SkiaSharp 图表页需要 WasmBuildNative=true，将 libSkiaSharp 链入 dotnet.native.wasm（首次构建约 8–10 分钟）
RUN dotnet publish WebBlazor.csproj \
    -c Release \
    -o /app/publish \
    /p:BaseOutputPath=/tmp/build/ \
    /p:WasmBuildNative=true

# SkiaSharp / SQLitePCLRaw 会发布全部 RID 的原生资产（含数百 MB 的 Windows PDB）。
# Linux 容器只需 linux-x64（及 musl 变体），WASM 运行时在 wwwroot/_framework，不在这里。
RUN find /app/publish/runtimes -mindepth 1 -maxdepth 1 -type d \
        ! -name 'linux-x64' ! -name 'linux-musl-x64' -exec rm -rf {} + \
    && find /app/publish/runtimes -name '*.pdb' -delete

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8780
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8780

RUN mkdir -p /app/data /app/logs

COPY --from=build /app/publish .
# 随镜像带上仓库中已有的 SQLite 数据（首次启动由卷从镜像初始化）
COPY --from=build /src/Data/ /app/data/

ENTRYPOINT ["dotnet", "WebBlazor.dll"]
