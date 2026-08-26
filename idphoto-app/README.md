# idphoto-app（前端 H5）

uni-app（Vue3 + Vite）证件照前端，仅运行 H5。

## 启动

```powershell
npm install
npm run dev:h5 -- --host 0.0.0.0
```

- 电脑：http://localhost:5173
- 手机：http://电脑IP:5173（同一 WiFi，需 `--host 0.0.0.0`）

## 说明

- 后端地址在 `src/pages/index/index.vue` 中通过 `http://${location.hostname}:8080` 动态拼接，电脑/手机访问自动指向正确后端。
- 仅 H5 端：`save()` 使用 `document` / `navigator`，不在小程序端生效。
- 安装依赖时若被安全删除拦截，先执行 `$env:NODE_SAFE_DELETE_DISABLED="1"` 再 `npm install`。

## 功能

- 规格：一寸 / 大一寸 / 二寸 / 小二寸；底色：白 / 蓝 / 红。
- 一版张数：1 / 2 / 4 / 6 / 8 / 12 / 16，默认 8 张。
- 切换规格 / 底色 / 张数时已选照片会**复用原图直接重新生成**，无需再次上传。
- 结果以卡片 + 棋盘格衬底展示：抠图透明 PNG、标准证件照、六寸排版。

## 打包

```powershell
npm run build:h5   # 产物在 dist/build/h5
```
