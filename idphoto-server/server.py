# server.py
import io
import os
import uuid

# 权重目录：跟随项目迁移，放项目内 .u2net（避免依赖用户家目录）
# rembg 通过环境变量 U2NET_HOME 决定权重加载路径，必须在 import rembg 前设置
PROJECT_DIR = os.path.dirname(os.path.abspath(__file__))
U2NET_HOME = os.path.join(PROJECT_DIR, ".u2net")
os.environ["U2NET_HOME"] = U2NET_HOME
os.makedirs(U2NET_HOME, exist_ok=True)

from fastapi import FastAPI, File, Form, UploadFile
from fastapi.middleware.cors import CORSMiddleware
from fastapi.staticfiles import StaticFiles
from rembg import new_session, remove
from PIL import Image

# outputs 目录（自动生成，存放结果图）
OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "outputs")
os.makedirs(OUT_DIR, exist_ok=True)

app = FastAPI(title="ID Photo Service")

# H5 跨域支持（仅本地调试用途）
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)

# 结果图静态目录：通过 /files/xxx 暴露给前端
app.mount("/files", StaticFiles(directory=OUT_DIR), name="files")

# 抠图模型（权重位于项目内 .u2net，随代码迁移；birefnet-general ~972MB）
# 如需切换：u2net_human_seg / isnet-general-use / birefnet-general
session = new_session("birefnet-general")

# 规格表：宽 × 高（mm）
SIZES = {
    "一寸": (25, 35),   # 295×413 px
    "大一寸": (33, 48),  # 390×567 px
    "二寸": (35, 49),   # 413×579 px
    "小二寸": (35, 45),  # 413×531 px
}
# 底色表：RGB
COLORS = {
    "白色": (255, 255, 255),
    "蓝色": (67, 142, 219),   # #438EDB
    "红色": (255, 0, 0),
}
DPI = 300


def mm2px(mm: float) -> int:
    return round(mm / 25.4 * DPI)


@app.post("/idphoto")
async def idphoto(
    file: UploadFile = File(...),
    size: str = Form("一寸"),
    color: str = Form("蓝色"),
    copies: int = Form(4),
):
    if size not in SIZES:
        return {"status": "error", "msg": f"未知规格：{size}"}
    if color not in COLORS:
        return {"status": "error", "msg": f"未知底色：{color}"}
    if copies < 1:
        return {"status": "error", "msg": "张数必须 ≥ 1"}

    uid = uuid.uuid4().hex[:8]
    raw = await file.read()

    # ① 抠图 → 透明 PNG
    cut_bytes = remove(raw, session=session)
    cut_path = os.path.join(OUT_DIR, f"{uid}_cutout.png")
    with open(cut_path, "wb") as f:
        f.write(cut_bytes)
    person = Image.open(io.BytesIO(cut_bytes)).convert("RGBA")

    # ② 合成标准证件照（底色 + 规格尺寸）
    w, h = mm2px(SIZES[size][0]), mm2px(SIZES[size][1])
    canvas = Image.new("RGB", (w, h), COLORS[color])
    scale = (h * 0.9) / person.height          # 人像占高度 90%
    nw, nh = int(person.width * scale), int(person.height * scale)
    person = person.resize((nw, nh), Image.LANCZOS)
    canvas.paste(person, ((w - nw) // 2, int(h * 0.03)), person)  # 头顶留 3%
    std_path = os.path.join(OUT_DIR, f"{uid}_std.jpg")
    canvas.save(std_path, quality=95, dpi=(DPI, DPI))

    # ③ 六寸排版（152×102mm → 1800×1200px @300dpi）
    #    每行张数根据「规格尺寸 + 总张数」动态计算：
    #    - 枚举列数 c（1 .. 画布横向最多容纳数），对每种列数算出能完整排下
    #      所需的等比例缩放 scale（不缩放时 scale=1）；
    #    - 选「单张尽量大」（scale 最大）的方案，自然使列数尽量多、行数最少，
    #      符合证件照“一版多张”排版习惯；大规格多张时自动等比缩小塞入 6 寸。
    sheet = Image.new("RGB", (1800, 1200), "white")
    gap = 10
    max_cols = max(1, (1800 + gap) // (w + gap))   # 画布横向最多容纳张数
    best_c, best_scale = 1, 0.0
    for c in range(1, max_cols + 1):
        r = (copies + c - 1) // c
        # 该列数下，单张(含间距)能放的最大比例
        sw = 1800 / (c * w + (c - 1) * gap)
        sh = 1200 / (r * h + (r - 1) * gap)
        scale = min(1.0, sw, sh) * 0.98            # 只缩小不放大，留 2% 余量
        if scale > best_scale:                     # 单张越大越好 → 列数越多越好
            best_scale, best_c = scale, c
    cols = best_c
    rows = (copies + cols - 1) // cols
    nw, nh = max(1, int(w * best_scale)), max(1, int(h * best_scale))
    ngap = max(1, int(gap * best_scale))
    canvas = canvas.resize((nw, nh), Image.LANCZOS)
    w, h, gap = nw, nh, ngap
    total_w = cols * w + (cols - 1) * gap
    total_h = rows * h + (rows - 1) * gap
    x0 = (1800 - total_w) // 2
    y0 = (1200 - total_h) // 2
    for i in range(copies):
        r, c = divmod(i, cols)
        sheet.paste(canvas, (x0 + c * (w + gap), y0 + r * (h + gap)))
    layout_path = os.path.join(OUT_DIR, f"{uid}_layout.jpg")
    sheet.save(layout_path, quality=95, dpi=(DPI, DPI))

    return {
        "status": "ok",
        "cutout": f"/files/{uid}_cutout.png",
        "standard": f"/files/{uid}_std.jpg",
        "layout": f"/files/{uid}_layout.jpg",
        "count": copies,
    }
