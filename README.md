# DualCityHome（杭州 ↔ 新加坡双城 3D 小窝）

基于 **Unity 6 (`6000.3.5f2`) + URP** 搭建的 iPhone 全屏 PWA 空壳工程，已配置 **GitHub Actions 云端自动打 WebGL 包 + 自动发布到 GitHub Pages**（本机无需安装 WebGL 模块）。

## GitHub Actions 云端一键打包与发布步骤（首次配置 5 分钟）

### 1. 推送代码到 GitHub
在 GitHub 新建一个空仓库（例如 `DualCityHome`，设为 **Public** 可免费无限额度构建 + 免费用 GitHub Pages；若想更私密，后续可把产物包拖进 Cloudflare Pages），然后在 `D:\UnityProjects\DualCityHome` 目录运行：
```bash
git init -b main
git add .
git commit -m "init DualCityHome Unity 6 shell"
git remote add origin https://github.com/<你的用户名>/<仓库名>.git
git push -u origin main
```

### 2. 开启 GitHub Pages
进入仓库 **Settings → Pages → Build and deployment → Source**，选择 **GitHub Actions**。

### 3. 获取 Unity 6 免费个人许可证（`.ulf`，只需做一次）
1. 进入仓库 **Actions** 页面 → 左侧点击 **`1. Request Unity 6 License File (.alf)`** → 点右侧 **Run workflow**。
2. 等待约 1 分钟完成后，下载页面底部的产物 **`Unity-6000.3.5f2-Activation-ALF`**，解压得到 `Unity_v6000.3.5f2.alf`。
3. 浏览器打开 https://license.unity3d.com/manual 登录 Unity 账号，上传 `.alf`，选 **Unity Personal** → 下载生成的 `Unity_v6000.x.ulf`。
4. 回到 GitHub 仓库 **Settings → Secrets and variables → Actions → New repository secret**，添加以下 3 个 Secret：
   - `UNITY_LICENSE`：用记事本打开 `.ulf` 文件，**完整粘贴里面的全部 XML 文本**
   - `UNITY_EMAIL`：你的 Unity 账号邮箱
   - `UNITY_PASSWORD`：你的 Unity 账号密码

### 4. 自动构建与上 iPhone 桌面
1. 进仓库 **Actions → `2. Build & Deploy DualCityHome (iPhone WebGL PWA)` → Run workflow**（以后每次 `git push` 都会自动触发）。
2. 构建完成后，`deploy-pages` 下方会出现你的专属 HTTPS 网址（`https://<你的用户名>.github.io/<仓库名>/`）。
3. **你和新加坡的 TA 用 iPhone Safari 打开该网址 → 底部「分享 → 添加到主屏幕」**，桌面即可出现全屏双城小窝图标！
   - *(如杭州直连 `github.io` 偶尔偏慢，可直接下载同一次构建里的 `DualCityHome-WebGL-PWA` 压缩包，解压后整个文件夹拖到 Cloudflare Pages Direct Upload 即可秒级访问。)*
