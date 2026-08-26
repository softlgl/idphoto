# start-all-csharp.ps1
# 一键启动 C# 后端 + 前端 H5（后台运行）
# 用法（PowerShell）：.\start-all-csharp.ps1
# 说明：后端用 ASP.NET Core（idphoto-csharp），复用已下载的 birefnet-general.onnx，
#       接口与 Python 版一致（POST /idphoto 于 :8080），前端无需改动。

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

# 日志目录
$logDir = Join-Path $root "idphoto-app\logs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$backendDir  = Join-Path $root "idphoto-csharp"
$backendLog  = Join-Path $backendDir "backend.log"
$backendErr  = Join-Path $backendDir "backend.err"
$daemonFile  = Join-Path $backendDir "_backend_daemon.ps1"

# 先构建一次，保证 --no-build 可用
Write-Host ">>> 构建 C# 后端..."
Push-Location $backendDir
dotnet build -c Release 2>&1 | Select-Object -Last 3
Pop-Location

# 启动后端（后台守护进程，会自动重试）
Write-Host ">>> 启动 C# 后端（带自动重试）..."
Start-Process -NoNewWindow -FilePath "powershell.exe" `
    -ArgumentList "-ExecutionPolicy","Bypass","-File",$daemonFile,"-dir",$backendDir,"-log",$backendLog,"-port",8080 `
    -RedirectStandardOutput $backendLog `
    -RedirectStandardError $backendErr

# 启动前端
Write-Host ">>> 启动前端 H5 ..."
Start-Process -NoNewWindow -FilePath "cmd.exe" `
    -ArgumentList "/c","cd","/d",(Join-Path $root "idphoto-app"),"&&","npm","run","dev:h5","--","--host","0.0.0.0" `
    -RedirectStandardOutput (Join-Path $logDir "frontend.log") `
    -RedirectStandardError (Join-Path $logDir "frontend.err")

Write-Host ""
Write-Host "前后端已在后台启动。"
Write-Host "  前端: http://localhost:5173"
Write-Host "  后端: http://127.0.0.1:8080"
Write-Host "  后端日志: idphoto-csharp\backend.log"
Write-Host "  前端日志: idphoto-app\logs\frontend.log"
Write-Host ""
Write-Host "停止：关闭对应的 powershell.exe / node.exe / dotnet.exe 进程即可。"
