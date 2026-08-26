<template>
  <view class="page">
    <view class="hero">
      <view class="hero-deco hero-deco-1" />
      <view class="hero-deco hero-deco-2" />
      <view class="hero-content">
        <view class="hero-head">
          <view class="hero-badge">ID Photo</view>
          <svg class="hero-svg" viewBox="0 0 48 48" width="40" height="40" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
            <rect x="6" y="12" width="36" height="24" rx="4" />
            <circle cx="18" cy="22" r="3" />
            <path d="M14 32v-1a4 4 0 0 1 4-4 4 4 0 0 1 4 4v1" />
            <path d="M28 20h8M28 26h8" />
          </svg>
        </view>
        <view class="hero-title">证件照助手</view>
        <view class="hero-sub">一键生成 · 智能抠图 · 六寸排版</view>
      </view>
    </view>

    <view class="card">
      <view class="card-title">
        <text class="dot" />规格与底色
      </view>

      <view class="field-label">证件规格</view>
      <view class="chip-group">
        <view v-for="s in sizes" :key="s" class="chip" :class="{ active: form.size === s }" @tap="form.size = s">
          {{ s }}
        </view>
      </view>
      <view class="size-hint">当前规格：{{ sizeMap[form.size] }} mm · {{ pxMap[form.size] }} px @300dpi</view>

      <view class="field-label">背景颜色</view>
      <view class="chip-group">
        <view v-for="c in colors" :key="c" class="chip chip-color" :class="{ active: form.color === c }" @tap="form.color = c">
          <text class="swatch" :class="'bg-' + c" />{{ c }}
        </view>
      </view>

      <view class="field-label">一版张数</view>
      <view class="chip-group">
        <view v-for="n in copiesList" :key="n" class="chip" :class="{ active: form.copies === n }" @tap="form.copies = n">
          {{ n }}张
        </view>
      </view>
    </view>

    <button
      class="btn-primary"
      :class="{ 'is-loading': loading }"
      :disabled="loading"
      @tap="srcPath ? regenerate() : pickImage()"
    >{{ loading ? '生成中…' : (srcPath ? '重新生成' : '选择照片并生成') }}</button>
    <button v-if="srcPath" class="btn-ghost" :disabled="loading" @tap="pickImage()">重新选择照片</button>

    <view v-if="loading" class="loading">
      <view class="spinner" />
      <text class="loading-text">正在处理，请稍候…</text>
    </view>

    <view v-if="error" class="error">
      <text class="error-icon">!</text>
      <text>{{ error }}</text>
    </view>

    <view v-if="!results && !loading && !error" class="empty-hint">
      <view class="empty-icon">
        <text class="empty-icon-text">照</text>
      </view>
      <view class="empty-text">选择照片后即可生成证件照</view>
    </view>

    <view v-if="results" class="results">
      <view class="card result-card">
        <view class="card-title"><text class="dot" />抠图（透明）</view>
        <view class="checker"><image :src="results.cutout" class="img-contain" mode="widthFix" @tap="openPreview(results.cutout)" /></view>
        <button class="btn-ghost btn-sm" @tap="save(results.cutout, 'cutout')">保存抠图</button>
      </view>

      <view class="card result-card">
        <view class="card-title"><text class="dot" />标准证件照</view>
        <image :src="results.standard" class="img-fixed" mode="aspectFit" @tap="openPreview(results.standard)" />
        <button class="btn-ghost btn-sm" @tap="save(results.standard, 'standard')">保存标准照</button>
      </view>

      <view class="card result-card">
        <view class="card-title"><text class="dot" />六寸排版（{{ form.copies }}张）</view>
        <image :src="results.layout" class="img-fixed" mode="aspectFit" @tap="openPreview(results.layout)" />
        <button class="btn-primary btn-sm" @tap="save(results.layout, 'layout')">保存排版图</button>
      </view>
    </view>

    <!-- 预览遮罩：点击图片放大查看，点遮罩或关闭按钮退出；长按图片可保存 -->
    <view v-if="previewUrl" class="preview-mask" @tap="closePreview">
      <view class="preview-bar">
        <text class="preview-tip">点击空白关闭 · 长按图片可保存</text>
        <button class="btn-ghost btn-xs" @tap.stop="save(previewUrl, 'preview')">下载</button>
      </view>
      <text class="preview-close" @tap.stop="closePreview">✕</text>
      <image :src="previewUrl" class="preview-img" mode="widthFix" @tap.stop @longpress="save(previewUrl, 'preview')" />
    </view>

    <view v-if="saveTip" class="save-tip">{{ saveTip }}</view>
  </view>
</template>

<script setup>
import { ref, reactive } from 'vue'

const sizes = ['一寸', '大一寸', '二寸', '小二寸']
const colors = ['白', '蓝', '红']
const copiesList = [1, 2, 4, 6, 8, 12, 16]

// 与后端 Compose.cs / server.py 的 SIZES 保持一致（宽×高 mm，300dpi）
const sizeMap = { 一寸: '25×35', 大一寸: '33×48', 二寸: '35×49', 小二寸: '35×45' }
const pxMap = { 一寸: '295×413', 大一寸: '390×567', 二寸: '413×579', 小二寸: '413×531' }

const form = reactive({ size: '一寸', color: '白', copies: 8 })
const srcPath = ref('')
const srcFile = ref(null)
const results = ref(null)
const previewUrl = ref('')
const loading = ref(false)
const error = ref('')
const saveTip = ref('')
const BASE = `http://${location.hostname}:8080`

const colorMap = { 白: '白色', 蓝: '蓝色', 红: '红色' }

function pickImage() {
  const input = document.createElement('input')
  input.type = 'file'
  input.accept = 'image/*'
  input.onchange = onFileChange
  input.click()
}
function onFileChange(e) {
  const f = e.target.files && e.target.files[0]
  if (!f) return
  srcFile.value = f
  srcPath.value = URL.createObjectURL(f)
  uploadAndGenerate()
}

async function uploadAndGenerate() {
  if (!srcFile.value) return
  loading.value = true
  error.value = ''
  try {
    const form2 = new FormData()
    form2.append('file', srcFile.value)
    form2.append('size', form.size)
    form2.append('color', colorMap[form.color])
    form2.append('copies', String(form.copies))
    const res = await fetch(`${BASE}/idphoto`, { method: 'POST', body: form2 })
    const data = await res.json()
    if (data.status !== 'ok') { error.value = data.detail || '生成失败'; return }
    results.value = { cutout: BASE + data.cutout, standard: BASE + data.standard, layout: BASE + data.layout }
  } catch (e) {
    error.value = '网络错误：' + e.message
  } finally {
    loading.value = false
  }
}

function regenerate() {
  if (srcPath.value) uploadAndGenerate()
}
function openPreview(url) {
  previewUrl.value = url
}
function closePreview() {
  previewUrl.value = ''
}
function save(url, label = 'idphoto') {
  // 跨源（前端 5173 / 后端 8080 不同端口）时 <a download> 会失效并直接打开图片，
  // 改为 fetch 取 blob 再下载，规避跨源限制。
  // 抠图为 PNG（保留透明通道），其余为 JPG —— 按 URL 后缀推断扩展名，避免把透明图存成 jpg 丢通道。
  const ext = /\.png([?#]|$)/i.test(url) ? 'png' : 'jpg'
  const name = `idphoto_${label}.${ext}`
  fetch(url)
    .then(r => r.blob())
    .then(blob => {
      const obj = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = obj
      a.download = name
      document.body.appendChild(a)
      a.click()
      document.body.removeChild(a)
      URL.revokeObjectURL(obj)
      saveTip.value = `已触发下载（${name}），请在下载管理中查看`
    })
    .catch(() => { saveTip.value = '保存失败，请长按图片保存' })
  setTimeout(() => (saveTip.value = ''), 3000)
}
</script>

<style>
/* ============ 基础页面 ============ */
.page {
  min-height: 100vh;
  background: linear-gradient(180deg, #F2F4F8 0%, #E9EDF5 100%);
  padding: 24rpx 24rpx 60rpx;
  padding-top: calc(24rpx + env(safe-area-inset-top));
  padding-bottom: calc(60rpx + env(safe-area-inset-bottom));
  box-sizing: border-box;
}

/* ============ Hero 区域 ============ */
.hero {
  position: relative;
  margin: calc(-24rpx - env(safe-area-inset-top)) -24rpx 24rpx;
  padding: 64rpx 32rpx 52rpx;
  padding-top: calc(64rpx + env(safe-area-inset-top));
  background: linear-gradient(135deg, #4F6EF7 0%, #6A8BFF 55%, #8AA0FF 100%);
  border-radius: 0 0 40rpx 40rpx;
  color: #fff;
  box-shadow: 0 12rpx 32rpx rgba(79,110,247,.28);
  overflow: hidden;
}
.hero-content { position: relative; z-index: 2; }
.hero-head {
  display: flex; align-items: center; justify-content: space-between;
  margin-bottom: 16rpx;
}
.hero-svg {
  width: 56rpx; height: 56rpx;
  color: rgba(255,255,255,.92);
  filter: drop-shadow(0 2rpx 6rpx rgba(0,0,0,.12));
}
.hero-deco {
  position: absolute;
  border-radius: 50%;
  background: rgba(255,255,255,.12);
  filter: blur(2rpx);
  z-index: 1;
}
.hero-deco-1 {
  width: 280rpx; height: 280rpx;
  top: -120rpx; right: -80rpx;
  background: radial-gradient(circle at 30% 30%, rgba(255,255,255,.25), rgba(255,255,255,0) 70%);
}
.hero-deco-2 {
  width: 200rpx; height: 200rpx;
  bottom: -90rpx; left: -60rpx;
  background: radial-gradient(circle at 60% 40%, rgba(255,255,255,.2), rgba(255,255,255,0) 70%);
}
.hero-badge {
  display: inline-block;
  padding: 6rpx 18rpx;
  font-size: 20rpx;
  letter-spacing: 2rpx;
  background: rgba(255,255,255,.22);
  border-radius: 999rpx;
  backdrop-filter: blur(8rpx);
}
.hero-title { font-size: 48rpx; font-weight: 700; letter-spacing: 2rpx; line-height: 1.2; }
.hero-sub { margin-top: 12rpx; font-size: 24rpx; opacity: .9; }

/* ============ 卡片 ============ */
.card {
  background: #fff;
  border-radius: 28rpx;
  padding: 32rpx 28rpx 36rpx;
  margin-bottom: 24rpx;
  box-shadow: 0 8rpx 24rpx rgba(20,30,60,.06);
  border: 2rpx solid rgba(20,30,60,.04);
}
.card-title {
  display: flex; align-items: center;
  font-size: 30rpx; font-weight: 600; color: #1f2330;
  margin-bottom: 22rpx;
}
.dot {
  width: 8rpx; height: 26rpx;
  border-radius: 4rpx;
  background: linear-gradient(180deg, #4F6EF7, #8AA0FF);
  margin-right: 14rpx;
}
.field-label {
  font-size: 24rpx; color: #8a90a0;
  margin: 22rpx 0 14rpx;
  letter-spacing: 1rpx;
}
.size-hint {
  margin-top: 16rpx;
  font-size: 22rpx;
  color: #9aa0ad;
  letter-spacing: 1rpx;
}
.chip-group { display: flex; flex-wrap: wrap; gap: 16rpx; }
.chip {
  display: flex; align-items: center;
  padding: 16rpx 28rpx;
  border-radius: 999rpx;
  background: #F1F3F9;
  color: #4b5160;
  font-size: 26rpx;
  border: 2rpx solid transparent;
  transition: all .18s ease;
}
.chip:active { transform: scale(.96); }
.chip.active {
  background: linear-gradient(135deg, #EAF0FF, #DCE6FF);
  color: #3a55e0;
  border-color: #4F6EF7;
  font-weight: 600;
  box-shadow: 0 4rpx 12rpx rgba(79,110,247,.18);
}
.swatch {
  width: 24rpx; height: 24rpx;
  border-radius: 50%;
  margin-right: 10rpx;
  border: 1rpx solid rgba(0,0,0,.12);
  box-shadow: 0 2rpx 4rpx rgba(0,0,0,.08);
}
/* 与后端 Compose.cs / server.py 中 COLORS 的 RGB 值保持一致，避免 UI 预览色与打印结果产生落差 */
.bg-白 { background: #ffffff; }
.bg-蓝 { background: #438edb; }
.bg-红 { background: #ff0000; }

/* ============ 按钮 ============ */
.btn-primary {
  width: 100%; height: 92rpx; line-height: 92rpx;
  border-radius: 18rpx; border: none;
  background: linear-gradient(135deg, #4F6EF7, #6A8BFF);
  color: #fff; font-size: 30rpx; font-weight: 600;
  box-shadow: 0 10rpx 24rpx rgba(79,110,247,.32);
  transition: all .15s ease;
}
.btn-primary:active { transform: translateY(2rpx); box-shadow: 0 4rpx 12rpx rgba(79,110,247,.28); }
.btn-primary.is-loading,
.btn-primary[disabled] {
  opacity: .65;
  background: linear-gradient(135deg, #8AA0FF, #A8B8FF);
  box-shadow: none;
}
.btn-primary::after { border: none; }
.btn-sm { margin-top: 22rpx; height: 78rpx; line-height: 78rpx; font-size: 28rpx; }
.btn-ghost {
  width: 100%; height: 84rpx; line-height: 84rpx;
  border-radius: 18rpx; margin-top: 16rpx;
  background: #fff; color: #4F6EF7;
  border: 2rpx solid #d7e0ff; font-size: 28rpx;
  transition: all .15s ease;
}
.btn-ghost:active { background: #F5F8FF; }
.btn-ghost[disabled] { opacity: .5; }
.btn-ghost::after { border: none; }

/* ============ 加载状态 ============ */
.loading {
  display: flex; align-items: center; justify-content: center;
  gap: 14rpx;
  margin: 24rpx 0;
  color: #6b7280;
  font-size: 26rpx;
}
.spinner {
  width: 32rpx; height: 32rpx;
  border: 4rpx solid rgba(79,110,247,.18);
  border-top-color: #4F6EF7;
  border-radius: 50%;
  animation: spin .8s linear infinite;
}
@keyframes spin { to { transform: rotate(360deg); } }
.loading-text { letter-spacing: 1rpx; }

/* ============ 错误提示 ============ */
.error {
  display: flex; align-items: center; gap: 14rpx;
  background: #FFF1F1; color: #d93636;
  padding: 22rpx 24rpx;
  border-radius: 16rpx;
  margin: 16rpx 0; font-size: 26rpx;
  border: 2rpx solid rgba(217,54,54,.12);
}
.error-icon {
  display: inline-flex; align-items: center; justify-content: center;
  width: 36rpx; height: 36rpx;
  border-radius: 50%;
  background: #d93636; color: #fff;
  font-size: 26rpx; font-weight: 700;
  flex-shrink: 0;
}

/* ============ 空状态 ============ */
.empty-hint {
  display: flex; flex-direction: column; align-items: center;
  padding: 80rpx 32rpx;
  margin-top: 24rpx;
  color: #9aa0ad;
}
.empty-icon {
  width: 120rpx; height: 120rpx;
  border-radius: 50%;
  background: linear-gradient(135deg, #EAF0FF, #F1F3F9);
  display: flex; align-items: center; justify-content: center;
  margin-bottom: 24rpx;
  box-shadow: 0 4rpx 16rpx rgba(79,110,247,.08);
}
.empty-icon-text {
  font-size: 48rpx;
  color: #4F6EF7;
  font-weight: 600;
}
.empty-text { font-size: 26rpx; letter-spacing: 1rpx; }

/* ============ 结果区 ============ */
.results { margin-top: 12rpx; }
.result-card { animation: fade-in-up .4s ease both; }
.result-card:nth-child(2) { animation-delay: .06s; }
.result-card:nth-child(3) { animation-delay: .12s; }
@keyframes fade-in-up {
  from { opacity: 0; transform: translateY(16rpx); }
  to   { opacity: 1; transform: translateY(0); }
}
.result-card .img-contain { width: 60%; display: block; margin: 0 auto; transition: transform .18s ease; }
.result-card .img-contain:active { transform: scale(.97); }
.checker {
  background-color: #fff;
  background-image:
    linear-gradient(45deg, #e9edf5 25%, transparent 25%),
    linear-gradient(-45deg, #e9edf5 25%, transparent 25%),
    linear-gradient(45deg, transparent 75%, #e9edf5 75%),
    linear-gradient(-45deg, transparent 75%, #e9edf5 75%);
  background-size: 28rpx 28rpx;
  background-position: 0 0, 0 14rpx, 14rpx -14rpx, -14rpx 0;
  border-radius: 18rpx;
  padding: 28rpx;
  display: flex; justify-content: center;
  border: 2rpx solid rgba(20,30,60,.04);
}
.img-fixed {
  width: 100%; display: block;
  border-radius: 18rpx;
  background: #fff;
  border: 2rpx solid rgba(20,30,60,.04);
  transition: transform .18s ease;
}
.img-fixed:active { transform: scale(.99); }

/* ============ 保存提示 toast ============ */
.save-tip {
  position: fixed; left: 50%; bottom: 60rpx;
  bottom: calc(60rpx + env(safe-area-inset-bottom));
  transform: translateX(-50%);
  background: rgba(20,30,60,.92);
  color: #fff;
  padding: 18rpx 32rpx;
  border-radius: 999rpx;
  font-size: 26rpx;
  letter-spacing: 1rpx;
  box-shadow: 0 8rpx 24rpx rgba(0,0,0,.2);
  z-index: 100;
  animation: toast-in .25s ease;
}
@keyframes toast-in {
  from { opacity: 0; transform: translate(-50%, 20rpx); }
  to   { opacity: 1; transform: translate(-50%, 0); }
}

/* ============ 预览遮罩 ============ */
.preview-mask {
  position: fixed; inset: 0; z-index: 99;
  background: rgba(0,0,0,.9);
  display: flex; flex-direction: column;
  align-items: center; justify-content: center;
  padding: 40rpx; box-sizing: border-box;
  animation: mask-in .2s ease;
  backdrop-filter: blur(4rpx);
}
@keyframes mask-in { from { opacity: 0; } to { opacity: 1; } }
.preview-bar {
  position: absolute; top: 0; left: 0; right: 0;
  display: flex; align-items: center; justify-content: center; gap: 20rpx;
  padding: 28rpx; padding-top: calc(28rpx + env(safe-area-inset-top));
  color: #fff;
}
.preview-tip { font-size: 24rpx; opacity: .8; letter-spacing: 1rpx; text-align: center; }
.preview-close {
  position: absolute; right: 32rpx; top: 28rpx;
  top: calc(28rpx + env(safe-area-inset-top));
  width: 64rpx; height: 64rpx; line-height: 64rpx; text-align: center;
  font-size: 36rpx; color: #fff;
  background: rgba(255,255,255,.15);
  border-radius: 50%;
  border: 1rpx solid rgba(255,255,255,.3);
  transition: all .15s ease;
}
.preview-close:active { background: rgba(255,255,255,.28); transform: rotate(90deg); }
.btn-xs {
  width: auto; min-width: 120rpx; height: 64rpx; line-height: 64rpx;
  padding: 0 26rpx; margin: 0; border-radius: 999rpx;
  font-size: 26rpx;
  background: rgba(255,255,255,.15); color: #fff;
  border: 1rpx solid rgba(255,255,255,.4);
}
.btn-xs::after { border: none; }
.preview-img {
  max-width: 92%; max-height: 82%;
  border-radius: 16rpx;
  background: #fff;
  box-shadow: 0 12rpx 48rpx rgba(0,0,0,.5);
  animation: preview-in .25s ease;
}
@keyframes preview-in {
  from { opacity: 0; transform: scale(.96); }
  to   { opacity: 1; transform: scale(1); }
}
</style>
