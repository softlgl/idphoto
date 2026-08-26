# _backend_daemon.ps1
# C# 后端守护：进程异常退出时自动重启（最多 20 次）
# 由 start-all-csharp.ps1 调用，请勿单独运行。

param(
    [string]$dir,
    [string]$log,
    [int]$port = 8080,
    [int]$maxAttempts = 20
)

function Test-Port {
    try {
        $r = Invoke-WebRequest -Uri "http://127.0.0.1:$port/" -TimeoutSec 2 -UseBasicParsing
        return ($r.StatusCode -lt 500)
    } catch { return $false }
}

for ($i = 1; $i -le $maxAttempts; $i++) {
    if (Test-Port) { Write-Host "Backend already running."; exit 0 }
    Write-Host "Attempt $i of $maxAttempts - starting C# backend..."
    try {
        cmd.exe /c "cd /d `"$dir`" && dotnet run -c Release --no-build" *>&1 |
            Tee-Object -FilePath $log
    } catch {
        Write-Host "Launch error: $_"
    }
    if (Test-Port) { Write-Host "Backend is ready."; exit 0 }
    Write-Host "Backend exited, retrying in 5s..."
    Start-Sleep -Seconds 5
}
Write-Host "Reached max attempts. Check logs then run manually."
