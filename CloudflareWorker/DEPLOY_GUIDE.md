# DualCityHome 免费 Cloudflare Workers 部署指南（约 5 分钟，永久 0 元）

部署后，你的两台 iPhone 将立即获得：
- **真机实时双向同步**：切场景/姿态、开关灯、扔纸飞机、戳一戳、贴便利贴、每日一问、互设叫早闹钟全部同步
- **每天 13:14:00 准时 iOS 锁屏系统推送**（App 完全关闭也能弹系统横幅通知！）

---

## 第 1 步：生成专属 VAPID 推送密钥（本地运行 1 秒）

在 PowerShell 运行：
```powershell
python D:\UnityProjects\DualCityHome\CloudflareWorker\generate_vapid.py
```
把终端打印出的 `VAPID_PUBLIC_KEY` 和 `VAPID_PRIVATE_KEY` 先留着备用。

---

## 第 2 步：在 Cloudflare 免费创建 Worker + KV（网页点几下即可，零命令行）

1. 打开 [Cloudflare Dashboard](https://dash.cloudflare.com/) 免费注册/登录（不需要绑信用卡）。
2. 左侧菜单 **Storage & Databases → KV** → 点击 **Create a namespace**，名字填 `DUALCITY_KV`。
3. 左侧菜单 **Workers & Pages → Create → Create Worker**，名字填 `dualcity-sync`，点 **Deploy**。
4. 点 **Edit code**，把本地 `CloudflareWorker/worker.js` 的全部内容粘贴覆盖进去，点右上角 **Deploy**。
5. 回到该 Worker 页面，点顶部 **Settings**：
   - **Bindings → Add binding → KV namespace**：Variable name 填 `DUALCITY_KV`，选择刚才创建的 `DUALCITY_KV`。
   - **Variables and Secrets → Add**：
     - 添加 `VAPID_PUBLIC_KEY`（填入第 1 步公钥，选 Text 或 Secret 均可）
     - 添加 `VAPID_PRIVATE_KEY`（填入第 1 步私钥，**选 Secret 加密保存**）
     - 添加 `VAPID_SUBJECT`（填 `mailto:你的邮箱@example.com`）
   - **Trigger Events → Cron Triggers → Add Cron Trigger**：填入 `14 5 * * *`（即每天 UTC 05:14 = 北京/新加坡时间 **13:14:00** 准时触发！）。
6. 记下页面顶部的 Worker 网址，形如：`https://dualcity-sync.你的子域名.workers.dev`。

*(如果你本机装了 Node.js，也可以直接用 `wrangler.toml` 命令行一键部署：`npx wrangler kv namespace create DUALCITY_KV` → 填 id → `npx wrangler secret put VAPID_PUBLIC_KEY` → `npx wrangler secret put VAPID_PRIVATE_KEY` → `npx wrangler deploy`。)*

---

## 第 3 步：在两台 iPhone 上开启同步与 13:14 推送

1. 用 Safari 打开你的 GitHub Pages 网址 → 底部「分享」→ **添加到主屏幕** → **必须从桌面图标点开**。
2. 点击顶部状态栏的 **「13:14 · 联机」** 按钮（或底部 `Alarm` 里的设置）：
   - 粘贴刚才的 Worker 网址（如 `https://dualcity-sync.xxx.workers.dev`）
   - 两台手机填**同一个私密房间口令**（例如 `hz-sg-520`）→ 点 **保存并连接**
   - 点 **开启 iOS 锁屏 13:14 推送** → 在苹果弹窗里点 **允许**
   - 点 **立即发一条 13:14 测试推送** → 锁屏立刻能看到系统通知横幅！

---

## 第 4 步（可选）：30 秒配置「iPhone 原生闹钟直连」快捷指令

在两台 iPhone 的系统自带 **「快捷指令」** App 里新建一条快捷指令，命名为 **`DualCityAlarm`**：
1. 搜索并添加动作：**「创建闹钟」**
2. 把「时间」改为 **「快捷指令输入」**（如果希望自动带标签，可先用「拆分文本（按 `|`）」再分别填入时间和标签；仅填「快捷指令输入」也已完全可用！）
3. 之后在 DualCityHome 的 **Alarm** 面板里选时间点「一键写入 iPhone 闹钟」，就会直接把闹钟建进苹果原生「时钟」App！
