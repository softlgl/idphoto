# 证件照抠图 + 排版（纯 H5 · 本地运行）

> 本地运行的证件照工具：浏览器选图 → 后端抠图 → 换底色 → 标准证件照 → 六寸排版。

可选 **Python 后端**（FastAPI + rembg）或 **C# 后端**（ASP.NET Core + ONNX Runtime），接口一致、前端零改动。

| 平台 | 后端 | 前端 | 模型 | 许可证 |
|---|---|---|---|---|
| Windows / H5 | Python \| C# | uni-app / Vue3 | birefnet-general | MIT |

---

## ✨ 特性

- **发丝级抠图**：默认 `birefnet-general`，开源最强；可一键切 `u2net_human_seg` / `isnet-general-use`
- **标准规格**：一寸 / 大一寸 / 二寸 / 小二寸，300dpi 像素与物理尺寸均符合市场标准
- **标准底色**：白 `#FFFFFF` / 蓝 `#438EDB` / 红 `#FF0000`
- **六寸排版**：动态每行张数，单张尽量大、行数最少；大规格多张自动等比缩放塞入 6 寸
- **双后端可选**：Python（CPU 推理）/ C#（DirectML 加速，复用同一份权重）
- **纯 H5**：无需 HBuilderX、无需小程序，浏览器即开即用
- **局域网手机访问**：前端用 `location.hostname` 自动拼后端地址，电脑/手机访问零改动
- **微信兼容**：内置浏览器 `a[download]` 失效时自动转全屏预览长按保存
- **守护重试**：模型首次下载中断会自动重启（最多 20 次）

## 🧠 工作流

```
浏览器 H5（选图 → 上传 → 预览 → 保存）
        │  HTTP POST (multipart/form-data)
        ▼
本地后端  POST /idphoto  (Python :8080  或  C# :8080)
        ├─ rembg / ONNX Runtime  抠图 → 透明 PNG
        ├─ Pillow / ImageSharp    合成 → 底色 + 规格尺寸 (300dpi)
        └─ Pillow / ImageSharp    排版 → 六寸相纸拼图
        │
        ▼
outputs/  静态目录 → /files/xxx 返回前端展示
```

## 📁 目录结构

```
idphoto/
├── idphoto-server/             Python 后端（FastAPI + rembg + Pillow）
│   ├── server.py                  主服务
│   ├── requirements.txt           依赖
│   ├── .u2net/                    模型权重目录（首次自动下载）
│   ├── outputs/                   结果图自动生成
│   ├── setup-env.ps1              conda 环境 + 依赖安装
│   ├── start-server.ps1           启动后端（单次，:8080）
│   └── start-with-retry.ps1       启动后端（带自动重试）
├── idphoto-csharp/             可选：C# 后端（ASP.NET Core + ONNX Runtime + ImageSharp）
│   ├── Program.cs                 Web API（POST /idphoto，与 Python 版一致）
│   ├── Inference.cs               加载 birefnet-general.onnx + 后处理
│   ├── Compose.cs                 换底色 / 规格尺寸 / 六寸排版
│   └── _backend_daemon.ps1        异常退出自动重启守护
├── idphoto-app/                前端 uni-app H5（Vue3 + Vite）
│   ├── src/pages/index/index.vue  主页面
│   └── logs/                      前端运行时日志
├── start-all.ps1               一键启动（Python 后端 + 前端，后台运行）
├── start-all-csharp.ps1        一键启动（C# 后端 + 前端，后台运行）
├── stop-all.ps1                停止所有前后端进程
└── 实现方案.md                  设计文档（含完整 server.py 草案与踩坑记录）
```

## 🚀 快速开始

### 环境要求

| 项目 | 要求 | 备注 |
|---|---|---|
| OS | Windows | 脚本为 PowerShell |
| CPU | x64 即可 | 参考 Ryzen 7 8845H，u2net 约 1s/张 |
| 内存 | ≥ 8GB | birefnet 建议 16GB+ |
| 磁盘 | ≥ 2GB | 模型权重 + 输出图 |
| 网络 | 首次需联网 | 下载模型权重与 npm 依赖 |
| Python | 3.9 ~ 3.12（推荐 3.10） | 仅 Python 后端需要 |
| .NET | 10 | 仅 C# 后端需要 |
| Node.js | ≥ 16 | 前端 CLI |

### 一键启动（Python 后端，推荐）

```powershell
.\start-all.ps1
```

- 后端：`idphoto-server/start-with-retry.ps1`（自动重试，日志 `retry.log`）
- 前端：`npm run dev:h5 -- --host 0.0.0.0`（日志 `idphoto-app/logs/frontend.log`）

### 一键启动（C# 后端，可选）

无需装 Python/conda，已装 .NET 10 即可。**复用已下载的 `idphoto-server/.u2net/birefnet-general.onnx`**，接口与 Python 版完全一致，前端零改动。

```powershell
.\start-all-csharp.ps1
```

- 后端：ASP.NET Core（`dotnet run -c Release`），带自动重试守护（日志 `idphoto-csharp/backend.log`）
- 前端：同 Python 版

> 默认 **DirectML**（AMD/Intel 核显加速）。birefnet 部分算子在 DML 融合优化下会崩溃，故已关闭图优化（warm-up 后约 5~6s/张）。
> 如需更快更稳的纯 CPU 模式：
> ```powershell
> $env:IDPHOTO_CPU="1"; .\start-all-csharp.ps1
> ```

### 访问

| 场景 | 地址 |
|---|---|
| 电脑浏览器 | http://localhost:5173 |
| 手机浏览器 | http://电脑局域网IP:5173（与电脑同一 WiFi） |
| 后端 Swagger（Python 版） | http://127.0.0.1:8080/docs |

### 停止所有进程

```powershell
.\stop-all.ps1
```

## 📦 分步启动

### Python 后端

```powershell
cd idphoto-server
.\setup-env.ps1                 # 首次：创建 conda 环境 idphoto 并安装依赖
.\start-with-retry.ps1          # 启动（自动重试，监听 http://0.0.0.0:8080）
# 或单次启动（无重试）：.\start-server.ps1
```

### 前端

```powershell
cd idphoto-app
npm install                     # 首次安装依赖
npm run dev:h5 -- --host 0.0.0.0
```

打包：`npm run build:h5`（产物在 `dist/build/h5`）。

## 📖 使用流程

1. 选择「规格」（一寸/大一寸/二寸/小二寸）、「底色」（白/蓝/红）与「一版张数」（1/2/4/6/8/12/16，默认 8）
2. 点「选择照片并生成」→ 上传人像
3. 预览抠图、标准证件照、六寸排版
4. 切换规格/底色/张数时若已选照片，会**复用原图直接重新生成**，无需再次上传
5. 点「保存排版图」：普通浏览器直接下载；微信内置浏览器转全屏预览长按保存

## 🔌 API

### `POST /idphoto`（multipart/form-data）

| 参数 | 类型 | 必填 | 说明 |
|---|---|---|---|
| `file` | File | 是 | 人像照片 |
| `size` | string | 否 | 一寸 / 大一寸 / 二寸 / 小二寸，默认一寸 |
| `color` | string | 否 | 白色 / 蓝色 / 红色，默认蓝色 |
| `copies` | int | 否 | 一版张数，默认 4 |

**响应示例**

```json
{
  "status": "ok",
  "cutout":   "/files/a1b2c3d4_cutout.png",
  "standard": "/files/a1b2c3d4_std.jpg",
  "layout":   "/files/a1b2c3d4_layout.jpg",
  "count": 8
}
```

> 返回相对路径，前端拼接 `http://<主机>:8080` 前缀访问。

**curl 测试**

```bash
curl -X POST http://127.0.0.1:8080/idphoto \
  -F "file=@photo.jpg" \
  -F "size=一寸" \
  -F "color=蓝色" \
  -F "copies=8"
```

## 🎨 规格与底色速查

| 规格 | 物理尺寸 | 300dpi 像素 |
|---|---|---|
| 一寸 | 25×35mm | 295×413 |
| 大一寸 | 33×48mm | 390×567 |
| 二寸 | 35×49mm | 413×579 |
| 小二寸 | 35×45mm | 413×531 |

| 底色 | RGB | HEX |
|---|---|---|
| 白色 | 255, 255, 255 | #FFFFFF |
| 蓝色 | 67, 142, 219 | #438EDB |
| 红色 | 255, 0, 0 | #FF0000 |

## 🧩 排版规则（六寸 1800×1200px @300dpi）

- **动态每行张数**：根据规格宽度与总张数自动计算，优先用满横向（列数最多、行数最少）
  - 示例：一寸 8 张 → 5×2，二寸 4 张 → 4×1，小二寸 6 张 → 4×2
- **超限自动缩放**：大规格 + 多张（如二寸 16 张）在 6 寸内放不下时，整体等比缩小单张与间距，使整版刚好塞入（冲印店常用自适应方式）
- 版面整体居中，单张间留 10px 间距（缩放时同步缩小）

## 🤖 模型选型

修改 `server.py` 中 `new_session(...)` 即可切换（C# 版固定使用 `birefnet-general`）：

| 模型名 | 体积 | 单张耗时* | 效果 | 建议 |
|---|---|---|---|---|
| `u2net_human_seg` | ~170MB | ~1s | 人像专用，可用 | 打通链路起步 |
| `isnet-general-use` | ~170MB | ~1s | 边缘平滑 | 备选 |
| `birefnet-general` | ~850MB | ~5-8s | 发丝级，开源最强 | **默认** |

\* 以 Ryzen 7 8845H CPU 为参考。

> **首次运行会自动下载约 850MB 权重**，请耐心等待（控制台卡顿属正常）。建议先用 `start-with-retry.ps1` 应对下载中断。

## 🛠 技术栈

| 层 | 技术 |
|---|---|
| 前端 | uni-app（Vue3 + Vite，CLI 方式，仅 H5） |
| Python 后端 | FastAPI + rembg（ONNX Runtime CPU）+ Pillow |
| C# 后端 | ASP.NET Core + ONNX Runtime（DirectML/CPU）+ SixLabors.ImageSharp |
| 模型 | birefnet-general（默认）/ u2net_human_seg / isnet-general-use |

## ❓ 常见问题

| 问题 | 解决 |
|---|---|
| 首次卡在下载模型（Python 版） | 正在拉取权重（birefnet-general 约 972MB），耐心等待；网络差用 `start-with-retry.ps1` 自动重试 |
| C# 版要重新下载模型吗 | 不用。`idphoto-csharp` 直接读取 `idphoto-server/.u2net/birefnet-general.onnx` |
| C# 版后端起不来 / 端口被占 | 确认 `dotnet --version`（需 .NET 10）；8080 被占先 `.\stop-all.ps1` |
| C# 版 DirectML 报错 | 设 `$env:IDPHOTO_CPU="1"` 退回纯 CPU 模式 |
| 浏览器 CORS 错误 | Python 版确认 `server.py` 已启用 `CORSMiddleware`；C# 版已内置 CORS |
| 手机打不开页面 | 前端/后端均需 `--host 0.0.0.0`；放行 5173、8080 端口与防火墙 |
| npm 批量删除报错 | 设 `$env:NODE_SAFE_DELETE_DISABLED="1"` 后重试 `npm install`，残留 `.DELETE.*` 重命名恢复 |

## 🧭 升级路径

- **人脸自动定位**：接入 MediaPipe，按头高比例自动裁切（当前为整体缩放居中）
- **GPU 加速**：Windows 上换 `onnxruntime-directml` 利用 AMD 核显
- **迁移 HivisionIDPhotos**：保持 `/idphoto` 接口不变，仅替换内部抠图实现，或引入人脸定位 / KB 压缩 / 水印 / 服装替换
- **小程序端**：前端为 uni-app，可直接 `npm run dev:mp-weixin` 编译，仅需补充小程序保存逻辑

## 📄 许可证

MIT License。模型权重遵循各自原作许可证。
