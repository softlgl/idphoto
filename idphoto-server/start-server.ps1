# start-server.ps1
# 激活 conda 环境并启动 FastAPI 后端
# 用法（PowerShell）：.\start-server.ps1
# 注意：--host 0.0.0.0 必须，否则手机无法通过局域网 IP 访问

$ErrorActionPreference = "Stop"

# 切换到脚本所在目录（server.py 与 outputs/ 的相对路径依赖）
Set-Location -Path $PSScriptRoot

Write-Host ">>> 启动后端服务 http://0.0.0.0:8080  (Ctrl+C 停止)"
conda run -n idphoto uvicorn server:app --host 0.0.0.0 --port 8080
