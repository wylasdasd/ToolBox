# 导出可直接拷到远程机器的 Docker 部署包（无需 SSH、无需镜像仓库）。
# 本机会构建镜像并生成：
#   publish/docker/images.tar           两个镜像
#   publish/docker/docker-compose.yml   远程专用 compose（无 build 段）
#   publish/docker/deploy.sh            远程一键启动脚本
#   publish/docker/README.txt           说明
#
# 用法：
#   .\scripts\export-docker.ps1
#   .\scripts\export-docker.ps1 -SkipBuild   # 用本地已有镜像
#   .\scripts\export-docker.ps1 -OutDir D:\share\toolbox-docker

param(
    [string]$OutDir = "",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")

function Assert-LastExitCode($label) {
    if ($LASTEXITCODE -ne 0) {
        throw "$label failed with exit code $LASTEXITCODE"
    }
}

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw "Docker is not installed or not in PATH."
}

if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $RepoRoot "publish/docker"
}
$OutDir = [IO.Path]::GetFullPath($OutDir)
$tar = Join-Path $OutDir "images.tar"

Push-Location $RepoRoot
try {
    if (-not $SkipBuild) {
        Write-Host "[1/3] Building images..."
        & docker compose build toolbox-web webblazor
        Assert-LastExitCode "docker compose build"
    }
    else {
        Write-Host "[1/3] Skipping build (-SkipBuild)."
    }

    Write-Host "[2/3] Exporting images to $OutDir ..."
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    & docker save toolbox-web:latest webblazor:latest -o $tar
    Assert-LastExitCode "docker save"

    Copy-Item (Join-Path $RepoRoot "docker-compose.remote.yml") (Join-Path $OutDir "docker-compose.yml") -Force

    $deploy = @'
#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"
echo "Loading images..."
docker load -i images.tar
echo "Starting containers..."
docker compose up -d --remove-orphans
echo ""
echo "ToolBox Web:  http://$(hostname -I | awk '{print $1}'):18488"
echo "WebBlazor:    http://$(hostname -I | awk '{print $1}'):8780  (wyl / 123456)"
echo ""
echo "Stop:  docker compose down"
echo "Logs:  docker compose logs -f"
'@
    [IO.File]::WriteAllText((Join-Path $OutDir "deploy.sh"), $deploy, [Text.UTF8Encoding]::new($false))

    $readme = @'
远程部署包
==========

1. 把整个文件夹拷到远程机器（U 盘、网盘、FileZilla、scp 都行）。
2. 在远程机器上执行：
       cd <这个文件夹>
       bash deploy.sh
3. 浏览器打开：
       http://<远程IP>:18488      ToolBox 网页工具
       http://<远程IP>:8780       WebBlazor（账号 wyl / 123456）

说明：
- 远程机器需要 Docker Engine + Compose 插件，并放行 18488 / 8780 端口。
- docker-compose.yml 不含 build 段，远程不需要源码。
- WebBlazor 数据存在命名卷里，重复执行 deploy.sh 不会覆盖已有数据。
- 停止：docker compose down；日志：docker compose logs -f。
'@
    [IO.File]::WriteAllText((Join-Path $OutDir "README.txt"), $readme, [Text.UTF8Encoding]::new($false))

    $size = (Get-Item $tar).Length / 1GB
    Write-Host "[3/3] Done."
    Write-Host ""
    Write-Host "Deployment package: $OutDir"
    Write-Host ("images.tar size: {0:N2} GB" -f $size)
    Write-Host "Copy this folder to the remote machine, then run: bash deploy.sh"
}
finally {
    Pop-Location
}
