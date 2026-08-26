# start-with-retry.ps1
# 启动后端，并在进程异常退出时自动重启（应对 birefnet 权重下载中断）
# 用法（PowerShell）：.\start-with-retry.ps1

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

$maxAttempts = 20
$port = 8080

function Test-Port {
    try {
        $r = Invoke-WebRequest -Uri "http://127.0.0.1:$port/docs" -TimeoutSec 2 -UseBasicParsing
        return ($r.StatusCode -eq 200)
    } catch {
        return $false
    }
}

for ($i = 1; $i -le $maxAttempts; $i++) {
    if (Test-Port) {
        Write-Host "Backend already running."
        exit 0
    }

    Write-Host "Attempt $i of $maxAttempts - starting backend (downloading birefnet-general weights, auto-retry on interrupt)..."
    & conda run -n idphoto uvicorn server:app --host 0.0.0.0 --port $port

    if (Test-Port) {
        Write-Host "Backend is ready."
        exit 0
    }

    Write-Host "Backend exited (likely weights download interrupted), retrying in 5s..."
    Start-Sleep -Seconds 5
}

Write-Host "Reached max attempts. Check network then run start-server.ps1 manually."
