# setup-env.ps1
# 创建 conda 环境并安装后端依赖
# 用法（PowerShell）：.\setup-env.ps1

$ErrorActionPreference = "Stop"

Write-Host ">>> 创建 conda 环境 idphoto (python=3.10) ..."
conda create -n idphoto python=3.10 -y

Write-Host ">>> 激活环境并安装依赖 ..."
conda run -n idphoto pip install -U -r (Join-Path $PSScriptRoot requirements.txt)

Write-Host ">>> 校验依赖 ..."
conda run -n idphoto python -c "import rembg, fastapi, PIL, uvicorn; print('依赖 OK')"

Write-Host ""
Write-Host "环境就绪。运行 start-server.ps1 启动服务。"
