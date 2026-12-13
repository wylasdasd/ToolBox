# 通过 SSH 把本地构建好的两个镜像发布到远程机器（无需镜像仓库）。
# 前置条件：
#   1. 远程机器已安装 Docker Engine + Compose 插件，并放行 18488 / 8780 端口
#   2. 本机可免密 SSH / SCP 到远程（推荐 SSH key，脚本内不会交互输入密码）
#   3. 本机 Docker Desktop 正在运行
#
# Usage:
#   .\scripts\deploy-remote.ps1 -Server user@192.168.1.50
#   .\scripts\deploy-remote.ps1 -Server user@host -SshPort 2222 -RemoteDir /srv/toolbox
#   .\scripts\deploy-remote.ps1 -Server user@host -SkipBuild       # 用本地已有镜像
#   .\scripts\deploy-remote.ps1 -Server user@host -SkipImages      # 远程镜像已是最新，只重启
#   .\scripts\deploy-remote.ps1 -Server user@host -Down
#   .\scripts\deploy-remote.ps1 -Server user@host -Logs

param(
    [Parameter(Mandatory = $true)]
    [string]$Server,                       # user@host 或 host
    [string]$RemoteDir = "/opt/toolbox",
    [int]$SshPort = 22,
    [switch]$SkipBuild,
    [switch]$SkipImages,
    [switch]$KeepTar,
    [switch]$Down,
    [switch]$Logs
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")

function Assert-LastExitCode($label) {
    if ($LASTEXITCODE -ne 0) {
        throw "$label failed with exit code $LASTEXITCODE"
    }
}

function Get-SshArgs {
    $sshArgsLocal = @()
    if ($SshPort -ne 22) { $sshArgsLocal += @("-p", "$SshPort") }
    return $sshArgsLocal + @($Server)
}

function Get-ScpArgs {
    $scpArgsLocal = @()
    if ($SshPort -ne 22) { $scpArgsLocal += @("-P", "$SshPort") }
    return $scpArgsLocal
}

foreach ($cmd in @("docker", "ssh", "scp")) {
    if (-not (Get-Command $cmd -ErrorAction SilentlyContinue)) {
        throw "$cmd is not installed or not in PATH."
    }
}

$sshArgs = Get-SshArgs
$hostName = ($Server -replace '^.*@', '')

Push-Location $RepoRoot
try {
    if ($Down) {
        & ssh @sshArgs "cd '$RemoteDir' && docker compose down"
        Assert-LastExitCode "docker compose down"
        Write-Host "Remote containers stopped."
        return
    }

    if ($Logs) {
        & ssh @sshArgs "cd '$RemoteDir' && docker compose logs -f"
        return
    }

    Write-Host "[1/4] Checking remote Docker..."
    & ssh @sshArgs "docker version --format '{{.Server.Version}}' >/dev/null && docker compose version >/dev/null"
    Assert-LastExitCode "remote docker check"

    if (-not $SkipBuild) {
        Write-Host "[2/4] Building images locally..."
        & docker compose build toolbox-web webblazor
        Assert-LastExitCode "docker compose build"
    }
    else {
        Write-Host "[2/4] Skipping build (-SkipBuild)."
    }

    if (-not $SkipImages) {
        $tar = Join-Path ([IO.Path]::GetTempPath()) "toolbox-images-$([guid]::NewGuid().ToString('N')).tar"
        Write-Host "[3/4] Transferring images to $Server (this can take a while)..."
        try {
            & docker save toolbox-web:latest webblazor:latest -o $tar
            Assert-LastExitCode "docker save"

            & ssh @sshArgs "mkdir -p '$RemoteDir'"
            Assert-LastExitCode "mkdir remote dir"

            $scpArgs = Get-ScpArgs
            & scp @scpArgs $tar "${Server}:${RemoteDir}/toolbox-images.tar"
            Assert-LastExitCode "scp images"

            & ssh @sshArgs "docker load -i '$RemoteDir/toolbox-images.tar' && rm -f '$RemoteDir/toolbox-images.tar'"
            Assert-LastExitCode "docker load"
        }
        finally {
            if (-not $KeepTar -and (Test-Path $tar)) { Remove-Item $tar -Force }
        }
    }
    else {
        Write-Host "[3/4] Skipping image transfer (-SkipImages)."
    }

    Write-Host "[4/4] Starting remote containers..."
    $scpArgs = Get-ScpArgs
    & scp @scpArgs (Join-Path $RepoRoot "docker-compose.remote.yml") "${Server}:${RemoteDir}/docker-compose.yml"
    Assert-LastExitCode "scp compose file"

    & ssh @sshArgs "cd '$RemoteDir' && docker compose up -d --remove-orphans"
    Assert-LastExitCode "docker compose up"

    Write-Host ""
    Write-Host "Deployed. Open:"
    Write-Host "  http://${hostName}:18488   (ToolBox Web)"
    Write-Host "  http://${hostName}:8780    (WebBlazor, wyl / 123456)"
    Write-Host ""
    Write-Host "Logs: .\scripts\deploy-remote.ps1 -Server $Server -Logs"
    Write-Host "Stop: .\scripts\deploy-remote.ps1 -Server $Server -Down"
}
finally {
    Pop-Location
}
