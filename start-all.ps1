# start-all.ps1
# 一键启动前后端（后台运行）
# 用法（PowerShell）：.\start-all.ps1

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

# 创建前端日志目录
$logDir = Join-Path $root "idphoto-app\logs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null

# 启动后端（带自动重试守护）
Write-Host ">>> 启动后端（带自动重试）..."
Start-Process -NoNewWindow -FilePath "powershell.exe" `
    -ArgumentList "-ExecutionPolicy","Bypass","-File",(Join-Path $root "idphoto-server\start-with-retry.ps1") `
    -RedirectStandardOutput (Join-Path $root "idphoto-server\retry.log") `
    -RedirectStandardError (Join-Path $root "idphoto-server\retry.err")

# 启动前端
Write-Host ">>> 启动前端 H5 ..."
Start-Process -NoNewWindow -FilePath "cmd.exe" `
    -ArgumentList "/c","cd","/d",(Join-Path $root "idphoto-app"),"&&","npm","run","dev:h5","--","--host","0.0.0.0" `
    -RedirectStandardOutput (Join-Path $logDir "frontend.log") `
    -RedirectStandardError (Join-Path $logDir "frontend.err")

Write-Host ""
Write-Host "前后端已在后台启动。"
Write-Host "  前端: http://localhost:5173"
Write-Host "  后端: http://127.0.0.1:8080/docs"
Write-Host "  后端日志: idphoto-server\retry.log"
Write-Host "  前端日志: idphoto-app\logs\frontend.log"
Write-Host ""
Write-Host "停止：关闭对应的 powershell.exe / node.exe 进程即可。"
