# stop-all.ps1
# 停止所有由 start-all.ps1 / start-all-csharp.ps1 启动的进程
# 用法（PowerShell）：.\stop-all.ps1

$ErrorActionPreference = "SilentlyContinue"

function Kill-ByName {
    param([string]$name)
    $procs = Get-Process -Name $name -ErrorAction SilentlyContinue
    if ($procs) {
        $procs | Stop-Process -Force
        Write-Host "Stopped $name process (count: $($procs.Count))"
    } else {
        Write-Host "$name not running"
    }
}

# 后端：dotnet（ASP.NET Core）与可能的 Python uvicorn
Kill-ByName "dotnet"
Kill-ByName "python"
Kill-ByName "pythonw"

# 前端：node（含 npm/vite 子进程）
Kill-ByName "node"

# 守护进程：powershell 启动的 start-all / daemon 脚本
Get-CimInstance Win32_Process -Filter "Name = 'powershell.exe'" | ForEach-Object {
    $cmd = $_.CommandLine
    if ($cmd -match "start-all|start-all-csharp|_backend_daemon") {
        Stop-Process -Id $_.ProcessId -Force
        Write-Host "Stopped daemon PID $($_.ProcessId)"
    }
}

Write-Host ""
Write-Host "All stopped."
