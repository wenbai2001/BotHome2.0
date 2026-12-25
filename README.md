# BotHome2.0（杭州 ↔ 新加坡双城高清像素小窝）

基于 **Unity 6 (`6000.3.5f2`) + URP + Cloudflare Workers + Tencent EdgeOne Pages** 搭建的 iPhone 全屏 PWA 双人情侣应用。

## 核心特性
- **双城高清 960×720 像素同屏 + 物理多层遮挡**：杭州（家/公司/西湖）与新加坡（家/学校/公园/街道）实时天气窗外下雨、自然眨眼、窗外飘云、屏幕呼吸微光与咖啡热气。
- **每天 13:14 必做提醒 & 倒计时**：UTC+8 `13:14:00` 准点 iOS 锁屏系统推送 + App 内金色像素爱心雨心动时刻 + 在一起天数/下次见面倒计时。
- **iPhone 原生时钟闹钟直连**：通过 Apple 快捷指令 `BotHomeAlarm` 一键写入苹果自带「时钟」App，支持互相发叫早闹钟。
- **每日一问（双向盲盒）+ 冰箱便利贴**：每天一题，双方答完同时解锁彼此回答。
- **双机实时同步**：通过免费 Cloudflare Worker (`bothome-sync`) + 腾讯云 EdgeOne Pages 境外香港加速节点，杭州 5G 与新加坡免 VPN 秒开。

## 本地开发与发布
1. **Unity 6 内一键重建场景**：顶部菜单 **`BotHome2.0` → `1. Rebuild 2D Pixel Shell Scene & Settings`**（或 `3. Build Windows Quick Preview` 生成 `BotHome2.0.exe`）。
2. **推送代码自动构建 WebGL + `web-dist` 分支**：
   ```powershell
   git add -A
   git commit -m "update BotHome2.0"
   git push
   ```
3. **EdgeOne Pages 自动同步**：绑定仓库 `wenbai2001/BotHome2.0` 的 `web-dist` 分支（构建命令留空，输出目录 `.`）并绑定自有域名（Global 境外免备案节点）。
