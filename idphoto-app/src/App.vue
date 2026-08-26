<script>
export default {
  onLaunch: function () {
    console.log('App Launch')
  },
  onShow: function () {
    console.log('App Show')
  },
  onHide: function () {
    console.log('App Hide')
  },
}
</script>

<style>
/*每个页面公共css */
page {
  background: #E9EDF5;
  color: #1f2330;
  font-family: -apple-system, BlinkMacSystemFont, "PingFang SC", "Helvetica Neue", "Microsoft YaHei", sans-serif;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}

/* 移除移动端点击高亮，配合各组件 :active 自定义反馈 */
view, button, text, image { -webkit-tap-highlight-color: transparent; }

/* button 重置默认边框/圆角，统一由各页面自定义 */
button { box-sizing: border-box; }
button::after { border: none; }
</style>
