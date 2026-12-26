/* BotHome2.0 v3.0 — Native-Feel Cozy Web App (60fps Retina Canvas 2D + Apple-Grade Glass UI) */
(() => {
  "use strict";

  const DAILY_QUESTIONS = [
    "如果此刻能瞬间传送到对方身边 1 小时，你最想一起做什么？",
    "今天有没有哪一个瞬间，让你突然很想念对方？",
    "下次见面，第一顿饭你想和 TA 一起吃什么？",
    "用一个词形容你眼里的 TA，为什么是这个词？",
    "你最喜欢 TA 身上哪一个小习惯或小动作？",
    "如果周末两人关掉手机宅在家里一整天，你会怎么安排？",
    "回忆一下，让你心动到心跳加速的一个瞬间是什么？",
    "给明天的自己和 TA 许一个小愿望吧~",
    "杭州和新加坡之间如果有一扇任意门，你最想把门安在哪个角落？",
    "今天天气怎么样？心情打几分（1-10分）？",
    "有没有一首歌，每次听到都会立刻想起 TA？",
    "如果一起去旅行不限预算，你第一个想去的地方是哪里？",
    "你觉得两人在一起后，自己最大的变化是什么？",
    "如果可以给 TA 颁一个搞笑奖项，你想颁什么奖？",
    "睡前最后一件想对 TA 说的话是什么？",
    "你最期待下次见面时，一起去打卡的哪件小事？",
    "如果现在一起看一场电影，你会选哪一部？",
    "TA 做过哪件看似很小、但让你记了很久的暖心事？",
    "如果能养一只属于你们的小宠物，想养什么、叫什么名字？",
    "今天吃到最好吃的东西是什么？想不想带 TA 一起吃？",
    "你最喜欢 TA 穿什么风格的衣服或什么表情？",
    "如果给你们未来的小家选一个必备角落，你最想要什么？",
    "最近有没有一件小成就或者开心事想跟 TA 炫耀？",
    "异地的时候，什么方式最能让你觉得 TA 就在身边？",
    "用三句话夸夸今天的 TA 吧！",
    "如果明天放假一天，最想和 TA 早上睡到几点再干嘛？",
    "你手机里最舍不得删掉的一张关于 TA 的照片是什么画面？",
    "如果两人一起学一项新技能，你想学什么？",
    "对未来一年里的我们，你最期待实现哪一件事？",
    "此时此刻，想给屏幕那头的 TA 一个拥抱还是一个脑瓜崩？",
  ];

  const ROMANTIC_1314_QUOTES = [
    "13:14 一生一世，隔着 3,580 km 也在同一秒想你 💕",
    "叮咚！杭州 ↔ 新加坡 13:14 心动同步时间到 ✨",
    "无论西湖微风还是滨海湾晚霞，13:14 这一刻只属于我们 ✈️",
    "今天也是认真喜欢你的一天，快点开小窝看看 TA 在干嘛~",
    "13:14 准点报到！给对面的 TA 扔一架纸飞机吧 💌",
    "同在 UTC+8 的这一分钟，全世界只有我们的小窝在发光 🌟",
  ];

  // 6 Mood Expressions for Couple Mood Calendar
  const MOODS = [
    { key: "ecstatic", emoji: "🤩", label: "相当开心" },
    { key: "happy",    emoji: "😊", label: "愉悦" },
    { key: "gloomy",   emoji: "😒", label: "郁闷" },
    { key: "painful",  emoji: "😖", label: "非常痛苦" },
    { key: "sad",      emoji: "😢", label: "伤心" },
    { key: "tired",    emoji: "🥱", label: "劳累" },
  ];
  const MOOD_MAP = Object.fromEntries(MOODS.map((m) => [m.key, m]));

  // Fix iOS Standalone PWA bottom solid-gap bug (WebKit black-translucent 100dvh drops top status-bar height!)
  function syncTrueViewportHeight() {
    const isStandalone = window.navigator.standalone === true || window.matchMedia("(display-mode: standalone)").matches;
    let h = window.innerHeight;
    if (isStandalone && window.innerWidth < window.innerHeight && window.screen && window.screen.height) {
      const diff = window.screen.height - window.innerHeight;
      if (diff >= 18 && diff <= 110) h = window.screen.height;
    }
    document.documentElement.style.setProperty("--app-h", h + "px");
  }
  syncTrueViewportHeight();

  // Exact scene/state schema matching Cloudflare KV (100% compatible with existing room data)
  const CITY_CONFIG = {
    hz: {
      name: "杭州",
      partnerName: "新加坡",
      scenes: [
        {
          id: 0, label: "家", states: [
            { id: 0, label: "待机", emoji: "🏠", desc: "在温暖小窝里等你" },
            { id: 1, label: "躺床", emoji: "📱", desc: "窝在床上刷手机" },
            { id: 2, label: "电脑", emoji: "💻", desc: "在书桌前打字发呆" },
            { id: 5, label: "睡眠", emoji: "🌙", desc: "关灯安睡晚安好梦" },
          ],
        },
        {
          id: 1, label: "公司", states: [
            { id: 3, label: "工作", emoji: "☕", desc: "工位上认真搬砖" },
            { id: 4, label: "健身", emoji: "💪", desc: "公司健身房举铁中" },
          ],
        },
        {
          id: 2, label: "户外", states: [
            { id: 0, label: "西湖漫步", emoji: "🌿", desc: "西湖畔吹吹微风" },
          ],
        },
      ],
    },
    sg: {
      name: "新加坡",
      partnerName: "杭州",
      scenes: [
        {
          id: 0, label: "家", states: [
            { id: 0, label: "待机", emoji: "🏡", desc: "在温馨小屋里想你" },
            { id: 1, label: "躺床", emoji: "📱", desc: "窝在被窝里刷手机" },
            { id: 5, label: "睡眠", emoji: "🌙", desc: "拉上夜幕安心入睡" },
          ],
        },
        {
          id: 1, label: "学校", states: [
            { id: 2, label: "学习", emoji: "📚", desc: "图书馆认真学习中" },
          ],
        },
        {
          id: 2, label: "户外", states: [
            { id: 3, label: "公园", emoji: "🌴", desc: "滨海湾花园散散心" },
            { id: 4, label: "街道", emoji: "🌇", desc: "新加坡街头逛一逛" },
          ],
        },
      ],
    },
  };

  // Exact pixel-verified illustration presets (960x720 coordinate space) with Day/Dusk/Night sky keyframes
  const HZ_WIN = { x: 0.31, y: 0.20, w: 0.38, h: 0.31 };
  const SG_WIN = { x: 0.27, y: 0.14, w: 0.41, h: 0.39 };
  const FULL_WIN = { x: 0, y: 0, w: 1, h: 1 };

  const HZ_HOME_SKY = { day: "hz_home_sky_day", dusk: "hz_home_sky_dusk", night: "hz_home_sky_night" };
  const SG_HOME_SKY = { day: "sg_home_sky_day", dusk: "sg_home_sky_dusk", night: "sg_home_sky_night" };
  const HZ_WORK_SKY = { day: "hz_office_work_sky_day", dusk: null, night: "hz_office_work_sky" };
  const HZ_GYM_SKY  = { day: "hz_office_gym_sky_day",  dusk: null, night: "hz_office_gym_sky" };
  const SG_SCH_SKY  = { day: "sg_school_work_sky_day", dusk: "sg_school_work_sky", night: "sg_school_work_sky_night" };

  const PRESETS = {
    hz_0_0: { file: "hz_home_idle", skySet: HZ_HOME_SKY, outdoor: false, sleep: false, hasReact: true, char: [0.680, 0.615], bubble: [0.680, 0.165], win: HZ_WIN, blink: [0.66667, 0.33611], glow: [0.76, 0.46, 0.22, "rgba(155,212,255,0.16)"] },
    hz_0_1: { file: "hz_home_bed", skySet: HZ_HOME_SKY, outdoor: false, sleep: false, hasReact: true, char: [0.185, 0.650], bubble: [0.160, 0.420], win: HZ_WIN, blink: [0.16354, 0.53056], glow: [0.295, 0.615, 0.18, "rgba(155,212,255,0.13)"] },
    hz_0_2: { file: "hz_home_pc", skySet: HZ_HOME_SKY, outdoor: false, sleep: false, hasReact: true, char: [0.608, 0.535], bubble: [0.608, 0.275], win: HZ_WIN, blink: [0.61458, 0.43056], glow: [0.775, 0.495, 0.24, "rgba(155,212,255,0.18)"] },
    hz_0_5: { file: "hz_home_sleep", skySet: HZ_HOME_SKY, outdoor: false, sleep: true, hasReact: false, char: [0.180, 0.650], bubble: [0.170, 0.430], win: HZ_WIN, zzz: [0.165, 0.505] },
    hz_1_3: { file: "hz_office_work", skySet: HZ_WORK_SKY, outdoor: false, sleep: false, hasReact: false, char: [0.720, 0.380], bubble: [0.720, 0.150], win: { x: 0, y: 0, w: 1, h: 0.66 }, blink: [0.70104, 0.36111], glow: [0.495, 0.460, 0.26, "rgba(255,220,145,0.18)"], steam: [0.092, 0.730] },
    hz_1_4: { file: "hz_office_gym", skySet: HZ_GYM_SKY, outdoor: false, sleep: false, hasReact: false, char: [0.490, 0.380], bubble: [0.490, 0.150], win: { x: 0.62, y: 0.10, w: 0.38, h: 0.48 }, blink: [0.50938, 0.32222], glow: [0.48, 0.15, 0.25, "rgba(255,240,205,0.14)"] },
    hz_2_0: { file: "hz_outdoor", skySet: null, outdoor: true, sleep: false, hasReact: false, char: [0.640, 0.360], bubble: [0.640, 0.130], win: FULL_WIN, blink: [0.62292, 0.30556], glow: [0.24, 0.42, 0.28, "rgba(255,210,145,0.15)"] },

    sg_0_0: { file: "sg_home_idle", skySet: SG_HOME_SKY, outdoor: false, sleep: false, hasReact: true, char: [0.350, 0.563], bubble: [0.350, 0.178], win: SG_WIN, blink: [0.35833, 0.32083], glow: [0.795, 0.475, 0.26, "rgba(255,218,142,0.18)"] },
    sg_0_1: { file: "sg_home_bed", skySet: SG_HOME_SKY, outdoor: false, sleep: false, hasReact: true, char: [0.867, 0.548], bubble: [0.872, 0.341], win: SG_WIN, blink: [0.87813, 0.50000], glow: [0.810, 0.555, 0.20, "rgba(255,218,142,0.16)"] },
    sg_0_5: { file: "sg_home_sleep", skySet: SG_HOME_SKY, outdoor: false, sleep: true, hasReact: false, char: [0.865, 0.585], bubble: [0.865, 0.380], win: SG_WIN, zzz: [0.860, 0.480] },
    sg_1_2: { file: "sg_school_work", skySet: SG_SCH_SKY, outdoor: false, sleep: false, hasReact: false, char: [0.630, 0.380], bubble: [0.630, 0.140], win: { x: 0, y: 0, w: 0.62, h: 0.62 }, blink: [0.61042, 0.37361], glow: [0.185, 0.505, 0.26, "rgba(255,218,142,0.18)"] },
    sg_2_3: { file: "sg_outdoor_park", skySet: null, outdoor: true, sleep: false, hasReact: false, char: [0.500, 0.440], bubble: [0.500, 0.190], win: FULL_WIN, blink: [0.51146, 0.39306], glow: [0.22, 0.36, 0.28, "rgba(255,220,164,0.14)"] },
    sg_2_4: { file: "sg_outdoor_street", skySet: null, outdoor: true, sleep: false, hasReact: false, char: [0.670, 0.580], bubble: [0.670, 0.380], win: FULL_WIN, blink: [0.67500, 0.54583], glow: [0.26, 0.42, 0.26, "rgba(255,214,142,0.16)"] },
  };

  function getPreset(city, sceneId, stateId) {
    const key = `${city}_${sceneId}_${stateId}`;
    if (PRESETS[key]) return PRESETS[key];
    // Fallback to first valid state in that scene
    const cfg = CITY_CONFIG[city];
    const sc = cfg.scenes.find((s) => s.id === sceneId) || cfg.scenes[0];
    const st = sc.states[0];
    return PRESETS[`${city}_${sc.id}_${st.id}`] || PRESETS[`${city}_0_0`];
  }

  function getSceneStateLabel(city, sceneId, stateId) {
    const cfg = CITY_CONFIG[city];
    const sc = cfg.scenes.find((s) => s.id === sceneId) || cfg.scenes[0];
    const st = sc.states.find((x) => x.id === stateId) || sc.states[0];
    if (city === "hz" && sc.id === 2) return "户外 · 西湖";
    return `${sc.label} · ${st.label}`;
  }

  // ===== Utilities & Persistent State =====
  function getUtc8Parts(now = new Date()) {
    const u = new Date(now.getTime() + 8 * 3600 * 1000);
    const y = u.getUTCFullYear();
    const m = String(u.getUTCMonth() + 1).padStart(2, "0");
    const d = String(u.getUTCDate()).padStart(2, "0");
    const dayNum = Math.floor(Date.UTC(y, u.getUTCMonth(), u.getUTCDate()) / 86400000);
    return { dateStr: `${y}-${m}-${d}`, hh: u.getUTCHours(), mm: u.getUTCMinutes(), ss: u.getUTCSeconds(), dayNum };
  }

  function daysBetween(a, b) {
    if (!a || !b) return null;
    const pa = a.split("-").map(Number);
    const pb = b.split("-").map(Number);
    if (pa.length !== 3 || pb.length !== 3) return null;
    const ta = Date.UTC(pa[0], pa[1] - 1, pa[2]);
    const tb = Date.UTC(pb[0], pb[1] - 1, pb[2]);
    if (Number.isNaN(ta) || Number.isNaN(tb)) return null;
    return Math.round((tb - ta) / 86400000);
  }

  function safeParse(raw, fallback) {
    try { return raw ? JSON.parse(raw) : fallback; } catch (_) { return fallback; }
  }

  const urlParams = new URLSearchParams(window.location.search);
  const urlRole = (urlParams.get("role") || urlParams.get("me") || "").toLowerCase();
  const savedRole = localStorage.getItem("dc_role");
  const initialRole = (urlRole === "sg" || urlRole === "singapore") ? "sg"
    : (urlRole === "hz" || urlRole === "hangzhou") ? "hz"
    : (savedRole === "sg" || savedRole === "hz") ? savedRole : "";

  const store = {
    role: initialRole || "hz",
    hasPickedRole: Boolean(initialRole),
    hz: {
      scene: Number(localStorage.getItem("bh_hz_scene") || 0),
      state: Number(localStorage.getItem("bh_hz_state") || 0),
    },
    sg: {
      scene: Number(localStorage.getItem("bh_sg_scene") || 0),
      state: Number(localStorage.getItem("bh_sg_state") || 0),
    },
    weather: {
      hz: { temp: null, raining: false, kind: "clear", cloudCover: 20, icon: "", sunriseH: 6.85, sunsetH: 17.15 },
      sg: { temp: null, raining: false, kind: "partly", cloudCover: 45, icon: "", sunriseH: 7.05, sunsetH: 19.05 },
    },
    workerUrl: window.location.origin,
    roomCode: localStorage.getItem("dc_room_code") || "hz-sg-1314",
    online: false,
    pushStatus: { hz: false, sg: false },
    anniversary: safeParse(localStorage.getItem("dc_anniversary"), { startDate: "", nextMeetDate: "", custom1314Msg: "" }),
    dailyQuestion: safeParse(localStorage.getItem("dc_daily_q"), null),
    dailyStats: safeParse(localStorage.getItem("dc_daily_stats"), null),
    moodCalendar: safeParse(localStorage.getItem("bh_mood_calendar"), {}),
    note: safeParse(localStorage.getItem("bh_note_obj"), { text: "", from: "", ts: 0 }),
    lastSeenPlaneId: Number(localStorage.getItem("dc_last_plane_id") || "0"),
    lastSeenPokeId: Number(localStorage.getItem("dc_last_poke_id") || "0"),
    lastSeenNoteTs: Number(localStorage.getItem("dc_last_note_ts") || "0"),
  };

  function ensureLocalDailyRecords() {
    const t = getUtc8Parts();
    const qIdx = Math.abs(t.dayNum) % DAILY_QUESTIONS.length;
    if (!store.dailyQuestion || store.dailyQuestion.date !== t.dateStr) {
      store.dailyQuestion = { date: t.dateStr, questionIndex: qIdx, hzAnswer: "", sgAnswer: "" };
      localStorage.setItem("dc_daily_q", JSON.stringify(store.dailyQuestion));
    }
    if (!store.dailyStats || store.dailyStats.date !== t.dateStr) {
      store.dailyStats = { date: t.dateStr, planeCount: 0, pokeCount: 0 };
      localStorage.setItem("dc_daily_stats", JSON.stringify(store.dailyStats));
    }
  }
  ensureLocalDailyRecords();

  // ===== Image Asset Loader (On-demand + silent background preload!) =====
  const imageCache = new Map();
  function loadImage(src) {
    if (!src) return null;
    if (imageCache.has(src)) return imageCache.get(src);
    const rec = { img: new Image(), loaded: false };
    rec.img.decoding = "async";
    rec.img.onload = () => { rec.loaded = true; };
    rec.img.src = src;
    imageCache.set(src, rec);
    return rec;
  }

  function getSceneImg(name) { return name ? loadImage(`assets/scenes/${name}.webp`) : null; }
  function getBlinkImg(name) { return name ? loadImage(`assets/blinks/blink_${name}.webp`) : null; }
  function getFxImg(name) { return loadImage(`assets/fx/${name}.webp`); }

  // Preload tiny FX sprites immediately (~4 KB total)
  const FX = {
    plane: getFxImg("plane"),
    heart: getFxImg("heart"),
    heartGold: getFxImg("heart_gold"),
    heartBubble: getFxImg("heart_bubble"),
    cloud: getFxImg("cloud"),
    glow: getFxImg("glow"),
    mote: getFxImg("mote"),
    sparkle: getFxImg("sparkle"),
    steam: getFxImg("steam"),
    zzz: getFxImg("zzz"),
  };

  function preloadPreset(preset) {
    if (!preset) return;
    getSceneImg(preset.file);
    if (preset.skySet) {
      if (preset.skySet.day) getSceneImg(preset.skySet.day);
      if (preset.skySet.dusk) getSceneImg(preset.skySet.dusk);
      if (preset.skySet.night) getSceneImg(preset.skySet.night);
    }
    if (preset.hasReact) {
      getSceneImg(preset.file + "_throw");
      getSceneImg(preset.file + "_happy");
    }
    if (preset.blink) getBlinkImg(preset.file);
  }

  function preloadCurrentRoomsFirst() {
    preloadPreset(getPreset("hz", store.hz.scene, store.hz.state));
    preloadPreset(getPreset("sg", store.sg.scene, store.sg.state));
    // Lazy-preload all remaining scenes quietly after initial paint
    setTimeout(() => {
      Object.values(PRESETS).forEach(preloadPreset);
    }, 1400);
  }

  // ===== Toast Helper =====
  let toastTimer = null;
  function showToast(msg) {
    const el = document.getElementById("toast");
    if (!el) return;
    el.textContent = msg;
    el.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove("show"), 2600);
  }

  // ===== Animation State (60fps Canvas 2D Engine) =====
  const anim = {
    hz: { pose: "base", poseUntil: 0, bubbleUntil: 0, blinkNext: 2.4, blinkUntil: 0, doubleBlink: false },
    sg: { pose: "base", poseUntil: 0, bubbleUntil: 0, blinkNext: 3.7, blinkUntil: 0, doubleBlink: false },
    plane: null, // { from, startTime, windupDur, flyDur, trail: [], seamBoosted: false }
    particles: [], // cross-stage hearts / sparkles / poke bursts
    rainHz: Array.from({ length: 48 }, (_, i) => ({ x: (i * 0.037 + 0.02) % 1, y: (i * 0.17) % 1, spd: 0.72 + (i % 5) * 0.11, len: 0.052 + (i % 3) * 0.018 })),
    rainSg: Array.from({ length: 48 }, (_, i) => ({ x: (i * 0.041 + 0.01) % 1, y: (i * 0.21) % 1, spd: 0.75 + (i % 5) * 0.10, len: 0.054 + (i % 3) * 0.018 })),
    snowHz: Array.from({ length: 32 }, (_, i) => ({ x: (i * 0.059 + 0.03) % 1, y: (i * 0.13) % 1, spd: 0.11 + (i % 4) * 0.03, r: 0.0045 + (i % 3) * 0.0018, phase: i * 0.9 })),
    snowSg: Array.from({ length: 32 }, (_, i) => ({ x: (i * 0.063 + 0.02) % 1, y: (i * 0.16) % 1, spd: 0.11 + (i % 4) * 0.03, r: 0.0045 + (i % 3) * 0.0018, phase: i * 1.1 })),
    stars: Array.from({ length: 18 }, (_, i) => ({ x: 0.06 + ((i * 0.193) % 0.88), y: 0.07 + ((i * 0.137) % 0.42), r: (i % 3 === 0 ? 1.5 : 1.0), phase: i * 1.3 })),
    lightning: { hz: { next: 8, until: 0 }, sg: { next: 11, until: 0 } },
    motes: Array.from({ length: 8 }, (_, i) => ({ x: 0.14 + (i * 0.11) % 0.76, y: 0.22 + (i * 0.17) % 0.64, phase: i * 1.15, spd: 0.35 + (i % 3) * 0.14 })),
    ambientBokeh: Array.from({ length: 16 }, (_, i) => ({
      x: (i * 0.073 + 0.03) % 1,
      y: (i * 0.137 + 0.05) % 1,
      r: 2.2 + (i % 4) * 1.6,
      phase: i * 0.9,
      vy: 0.008 + (i % 3) * 0.004,
      vx: ((i % 2 ? 1 : -1) * 0.004),
    })),
    celebrateUntil: 0,
    lastCelebrateSpawn: 0,
  };

  // ===== Canvas Sizing & Responsive Card Fit =====
  const canvasHz = document.getElementById("canvas-hz");
  const canvasSg = document.getElementById("canvas-sg");
  const canvasFx = document.getElementById("canvas-fx");
  const canvasAmb = document.getElementById("canvas-ambient");
  const ctxHz = canvasHz.getContext("2d");
  const ctxSg = canvasSg.getContext("2d");
  const ctxFx = canvasFx.getContext("2d");
  const ctxAmb = canvasAmb.getContext("2d");

  const cardHzEl = document.getElementById("card-hz");
  const cardSgEl = document.getElementById("card-sg");
  const stageEl = document.getElementById("stage");
  const roomsStackEl = document.getElementById("rooms-stack");

  function syncCanvasSize(canvas, cssW, cssH) {
    const dpr = Math.min(window.devicePixelRatio || 1, 2.5);
    const bw = Math.max(1, Math.round(cssW * dpr));
    const bh = Math.max(1, Math.round(cssH * dpr));
    if (canvas.width !== bw || canvas.height !== bh) {
      canvas.width = bw;
      canvas.height = bh;
    }
    return dpr;
  }

  function layoutStage() {
    const sr = stageEl.getBoundingClientRect();
    if (sr.width <= 0 || sr.height <= 0) return;

    const gap = sr.height < 520 ? 8 : 11;
    const maxCardH = (sr.height - gap - 4) / 2;
    const maxCardWByHeight = maxCardH * (4 / 3);
    const cardW = Math.floor(Math.min(sr.width, maxCardWByHeight));
    const cardH = Math.floor(cardW * 0.75);

    cardHzEl.style.width = cardW + "px";
    cardHzEl.style.height = cardH + "px";
    cardSgEl.style.width = cardW + "px";
    cardSgEl.style.height = cardH + "px";
    roomsStackEl.style.gap = gap + "px";

    syncCanvasSize(canvasHz, cardW, cardH);
    syncCanvasSize(canvasSg, cardW, cardH);
    syncCanvasSize(canvasFx, sr.width, sr.height);
    const ambH = parseInt(getComputedStyle(document.documentElement).getPropertyValue("--app-h"), 10) || window.innerHeight;
    syncCanvasSize(canvasAmb, window.innerWidth, ambH);
  }

  window.addEventListener("resize", () => { syncTrueViewportHeight(); layoutStage(); });
  window.addEventListener("orientationchange", () => setTimeout(() => { syncTrueViewportHeight(); layoutStage(); }, 120));
  if (typeof ResizeObserver !== "undefined") {
    new ResizeObserver(layoutStage).observe(stageEl);
  }

  // Coordinate mapping accounting for the 6px baked border crop on 960x720 source art
  const SRC_W = 960, SRC_H = 720, CROP = 6;
  const CROP_W = SRC_W - CROP * 2;
  const CROP_H = SRC_H - CROP * 2;

  function drawCroppedFull(ctx, rec, W, H) {
    if (!rec || !rec.loaded) return;
    ctx.drawImage(rec.img, CROP, CROP, CROP_W, CROP_H, 0, 0, W, H);
  }

  function normX(u, W) { return ((u * SRC_W - CROP) / CROP_W) * W; }
  function normY(v, H) { return ((v * SRC_H - CROP) / CROP_H) * H; }

  // Optional URL debug overrides (hidden from normal UI) for testing any time/weather instantly
  const simHourParam = urlParams.get("simHour");
  const simWeatherParam = urlParams.get("simWeather");

  function smoothstep(edge0, edge1, x) {
    const t = Math.max(0, Math.min(1, (x - edge0) / (edge1 - edge0)));
    return t * t * (3 - 2 * t);
  }

  // Continuous minute-by-minute Day / Golden Dusk-Dawn / Starry Night blend weights per city!
  function getSkyTimeWeights(city) {
    const w = store.weather[city];
    const sr = w.sunriseH ?? (city === "hz" ? 6.85 : 7.05);
    const ss = w.sunsetH ?? (city === "hz" ? 17.15 : 19.05);

    let hourFloat;
    if (simHourParam !== null && !Number.isNaN(Number(simHourParam))) {
      hourFloat = ((Number(simHourParam) % 24) + 24) % 24;
    } else {
      const u = getUtc8Parts();
      hourFloat = u.hh + u.mm / 60 + u.ss / 3600;
    }

    let day = 0, dusk = 0, night = 0;
    const dawnStart = sr - 0.85, dawnPeak = sr + 0.02, dawnEnd = sr + 0.90;
    const duskStart = ss - 0.95, duskPeak = ss - 0.05, duskEnd = ss + 0.85;

    if (hourFloat < dawnStart || hourFloat >= duskEnd) {
      night = 1;
    } else if (hourFloat < dawnPeak) {
      const k = smoothstep(dawnStart, dawnPeak, hourFloat);
      night = 1 - k;
      dusk = k;
    } else if (hourFloat < dawnEnd) {
      const k = smoothstep(dawnPeak, dawnEnd, hourFloat);
      dusk = 1 - k;
      day = k;
    } else if (hourFloat < duskStart) {
      day = 1;
    } else if (hourFloat < duskPeak) {
      const k = smoothstep(duskStart, duskPeak, hourFloat);
      day = 1 - k;
      dusk = k;
    } else {
      const k = smoothstep(duskPeak, duskEnd, hourFloat);
      dusk = 1 - k;
      night = k;
    }
    return { day, dusk, night, hourFloat };
  }

  function getEffectiveWeatherKind(city) {
    if (simWeatherParam) return simWeatherParam.toLowerCase();
    return store.weather[city].kind || "clear";
  }

  function renderRain(ctx, drops, count, speedMul, winRect, W, H, dt, isOutdoor, isStorm) {
    const rx = normX(winRect.x, W);
    const ry = normY(winRect.y, H);
    const rw = (winRect.w * SRC_W / CROP_W) * W;
    const rh = (winRect.h * SRC_H / CROP_H) * H;

    ctx.save();
    ctx.beginPath();
    ctx.rect(rx, ry, rw, rh);
    ctx.clip();
    ctx.strokeStyle = isStorm
      ? "rgba(210, 228, 252, 0.78)"
      : (isOutdoor ? "rgba(218, 236, 255, 0.56)" : "rgba(212, 234, 255, 0.66)");
    ctx.lineWidth = Math.max(1.1, W * (isStorm ? 0.0028 : 0.0022));
    ctx.lineCap = "round";

    const slant = isStorm ? 0.28 : 0.17;
    const n = Math.min(drops.length, count);
    for (let i = 0; i < n; i++) {
      const d = drops[i];
      d.y = (d.y + d.spd * speedMul * dt) % 1;
      d.x = (d.x - d.spd * speedMul * slant * dt + 1) % 1;
      const x1 = rx + d.x * rw;
      const y1 = ry + d.y * rh;
      const lenPx = d.len * H * (isStorm ? 1.25 : 1);
      ctx.beginPath();
      ctx.moveTo(x1, y1);
      ctx.lineTo(x1 - lenPx * slant, y1 + lenPx);
      ctx.stroke();
    }
    ctx.restore();
  }

  function renderSnow(ctx, flakes, winRect, W, H, tSec, dt) {
    const rx = normX(winRect.x, W);
    const ry = normY(winRect.y, H);
    const rw = (winRect.w * SRC_W / CROP_W) * W;
    const rh = (winRect.h * SRC_H / CROP_H) * H;

    ctx.save();
    ctx.beginPath();
    ctx.rect(rx, ry, rw, rh);
    ctx.clip();
    ctx.fillStyle = "rgba(248, 252, 255, 0.86)";
    for (const f of flakes) {
      f.y = (f.y + f.spd * dt) % 1;
      const fx = rx + ((f.x + Math.sin(tSec * 1.1 + f.phase) * 0.04 + 1) % 1) * rw;
      const fy = ry + f.y * rh;
      ctx.beginPath();
      ctx.arc(fx, fy, Math.max(1.2, f.r * W), 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.restore();
  }

  function renderWindowAtmosphere(ctx, city, preset, W, H, tSec, dt, tw, wKind) {
    const rx = normX(preset.win.x, W);
    const ry = normY(preset.win.y, H);
    const rw = (preset.win.w * SRC_W / CROP_W) * W;
    const rh = (preset.win.h * SRC_H / CROP_H) * H;
    const isHeavyCloud = wKind === "overcast" || wKind === "rain" || wKind === "drizzle" || wKind === "storm" || wKind === "fog" || wKind === "snow";

    ctx.save();
    ctx.beginPath();
    ctx.rect(rx, ry, rw, rh);
    ctx.clip();

    // 1. Subtle dusk golden horizon sheen for windows without a dedicated painted dusk keyframe
    if (preset.skySet && !preset.skySet.dusk && tw.dusk > 0.02) {
      const dg = ctx.createLinearGradient(0, ry, 0, ry + rh);
      dg.addColorStop(0, `rgba(116, 98, 168, ${(0.24 * tw.dusk).toFixed(3)})`);
      dg.addColorStop(0.55, `rgba(244, 146, 102, ${(0.34 * tw.dusk).toFixed(3)})`);
      dg.addColorStop(1, `rgba(255, 198, 120, ${(0.28 * tw.dusk).toFixed(3)})`);
      ctx.fillStyle = dg;
      ctx.fillRect(rx, ry, rw, rh);
    }

    // 2. Weather sky tone overlay (combines time-of-day brightness + weather mood!)
    if (wKind === "overcast") {
      const a = 0.28 + 0.10 * tw.day;
      ctx.fillStyle = tw.night > 0.5 ? `rgba(26, 34, 48, ${a.toFixed(3)})` : `rgba(148, 162, 178, ${a.toFixed(3)})`;
      ctx.fillRect(rx, ry, rw, rh);
    } else if (wKind === "drizzle" || wKind === "rain") {
      const a = wKind === "rain" ? 0.36 : 0.24;
      ctx.fillStyle = tw.night > 0.5 ? `rgba(18, 26, 42, ${a.toFixed(3)})` : `rgba(92, 114, 138, ${a.toFixed(3)})`;
      ctx.fillRect(rx, ry, rw, rh);
    } else if (wKind === "storm") {
      ctx.fillStyle = tw.night > 0.5 ? "rgba(14, 20, 34, 0.52)" : "rgba(48, 60, 80, 0.52)";
      ctx.fillRect(rx, ry, rw, rh);
      // Occasional distant lightning flash behind window glass
      const lt = anim.lightning[city];
      if (tSec >= lt.next) {
        lt.until = tSec + 0.16;
        lt.next = tSec + 7.5 + Math.random() * 7.5;
      }
      if (tSec < lt.until) {
        const flashA = Math.sin(((lt.until - tSec) / 0.16) * Math.PI) * 0.62;
        ctx.fillStyle = `rgba(232, 242, 255, ${flashA.toFixed(3)})`;
        ctx.fillRect(rx, ry, rw, rh);
      }
    } else if (wKind === "fog") {
      const fogCol = tw.night > 0.5 ? "rgba(130, 148, 172, 0.32)" : "rgba(226, 235, 242, 0.44)";
      ctx.fillStyle = fogCol;
      ctx.fillRect(rx, ry, rw, rh);
      for (let i = 0; i < 3; i++) {
        const mx = rx + (((tSec * (0.012 + i * 0.005) + i * 0.35) % 1.4) - 0.2) * rw;
        const my = ry + rh * (0.28 + i * 0.22);
        const mg = ctx.createRadialGradient(mx, my, 0, mx, my, rw * 0.45);
        mg.addColorStop(0, tw.night > 0.5 ? "rgba(182, 198, 218, 0.22)" : "rgba(255, 255, 255, 0.34)");
        mg.addColorStop(1, "rgba(255, 255, 255, 0)");
        ctx.fillStyle = mg;
        ctx.fillRect(rx, ry, rw, rh);
      }
    } else if (wKind === "snow") {
      ctx.fillStyle = tw.night > 0.5 ? "rgba(32, 42, 66, 0.28)" : "rgba(206, 220, 236, 0.26)";
      ctx.fillRect(rx, ry, rw, rh);
    }

    // 3. Celestial details when sky is visible (clear or partly cloudy)
    if (!isHeavyCloud) {
      // Soft sunny daytime warmth glow from upper window corner
      if (tw.day > 0.25) {
        const sunX = rx + rw * (city === "hz" ? 0.78 : 0.24);
        const sunY = ry + rh * 0.16;
        const sg = ctx.createRadialGradient(sunX, sunY, 0, sunX, sunY, rw * 0.55);
        sg.addColorStop(0, `rgba(255, 246, 206, ${(0.34 * tw.day).toFixed(3)})`);
        sg.addColorStop(1, "rgba(255, 246, 206, 0)");
        ctx.fillStyle = sg;
        ctx.fillRect(rx, ry, rw, rh);
      }
      // Subtle twinkling stars + crescent moon at night
      if (tw.night > 0.35) {
        const starMul = tw.night * (wKind === "partly" ? 0.55 : 0.95);
        for (const st of anim.stars) {
          const sx = rx + st.x * rw;
          const sy = ry + st.y * rh;
          const a = starMul * (0.35 + 0.65 * (0.5 + 0.5 * Math.sin(tSec * 2.1 + st.phase)));
          ctx.fillStyle = `rgba(255, 248, 224, ${a.toFixed(3)})`;
          ctx.fillRect(sx, sy, Math.max(1.2, st.r * (W / 420)), Math.max(1.2, st.r * (W / 420)));
        }
        // Soft glowing crescent moon
        const mx = rx + rw * (city === "hz" ? 0.80 : 0.22);
        const my = ry + rh * 0.18;
        const mr = Math.max(4, rw * 0.036);
        const mg = ctx.createRadialGradient(mx, my, 0, mx, my, mr * 3.2);
        mg.addColorStop(0, `rgba(255, 244, 206, ${(0.28 * starMul).toFixed(3)})`);
        mg.addColorStop(1, "rgba(255, 244, 206, 0)");
        ctx.fillStyle = mg;
        ctx.beginPath();
        ctx.arc(mx, my, mr * 3.2, 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = `rgba(255, 246, 214, ${(0.92 * starMul).toFixed(3)})`;
        ctx.beginPath();
        ctx.arc(mx, my, mr, 0, Math.PI * 2);
        ctx.fill();
      }
    }

    // 4. Drifting Time-Tinted & Weather-Scaled Clouds behind window mullions
    if (FX.cloud.loaded) {
      const cloudCount = wKind === "clear" ? 1 : (wKind === "partly" ? 3 : 4);
      const baseAlpha = wKind === "clear" ? 0.16 : (wKind === "partly" ? 0.34 : 0.48);
      for (let i = 0; i < cloudCount; i++) {
        const prog = ((tSec * (0.014 + i * 0.005) + i * 0.31) % 1.45) - 0.22;
        const cw = rw * (0.44 - (i % 3) * 0.06);
        const ch = cw * (FX.cloud.img.height / FX.cloud.img.width);
        ctx.save();
        ctx.globalAlpha = baseAlpha * (tw.night > 0.6 ? 0.62 : 1.0);
        if (wKind === "storm" || wKind === "rain" || wKind === "overcast") {
          ctx.filter = tw.night > 0.5 ? "brightness(0.45) saturate(0.5)" : "brightness(0.72) saturate(0.4)";
        } else if (tw.dusk > 0.45) {
          ctx.filter = "sepia(0.45) saturate(1.4) hue-rotate(-14deg) brightness(0.95)";
        } else if (tw.night > 0.5) {
          ctx.filter = "brightness(0.58) hue-rotate(195deg) saturate(0.7)";
        }
        ctx.drawImage(FX.cloud.img, rx + prog * rw, ry + rh * (0.08 + (i % 3) * 0.18), cw, ch);
        ctx.restore();
      }
    }

    ctx.restore();

    // 5. True Window-Occluded Precipitation (strictly BEHIND room walls & curtains!)
    if (wKind === "drizzle") renderRain(ctx, city === "hz" ? anim.rainHz : anim.rainSg, 14, 0.78, preset.win, W, H, dt, false, false);
    else if (wKind === "rain") renderRain(ctx, city === "hz" ? anim.rainHz : anim.rainSg, 30, 1.05, preset.win, W, H, dt, false, false);
    else if (wKind === "storm") renderRain(ctx, city === "hz" ? anim.rainHz : anim.rainSg, 46, 1.32, preset.win, W, H, dt, false, true);
    else if (wKind === "snow") renderSnow(ctx, city === "hz" ? anim.snowHz : anim.snowSg, preset.win, W, H, tSec, dt);
  }

  function renderRoom(city, ctx, canvas, tSec, dt) {
    const W = canvas.width;
    const H = canvas.height;
    if (W <= 0 || H <= 0) return;

    const st = store[city];
    const preset = getPreset(city, st.scene, st.state);
    const a = anim[city];
    const tw = getSkyTimeWeights(city);
    const wKind = getEffectiveWeatherKind(city);

    ctx.clearRect(0, 0, W, H);
    ctx.imageSmoothingEnabled = true;
    ctx.imageSmoothingQuality = "high";

    // Layer 0 & 0.5: Exact Zero-Bleed Continuous Time-of-Day Crossfaded Sky + Live Weather
    if (preset.skySet) {
      const recNight = getSceneImg(preset.skySet.night);
      const recDusk = preset.skySet.dusk ? getSceneImg(preset.skySet.dusk) : null;
      const recDay = getSceneImg(preset.skySet.day);

      if (recDusk) {
        if (tw.day > 0) {
          // Exact Day <-> Dusk blend (zero night bleed!)
          if (recDusk.loaded) drawCroppedFull(ctx, recDusk, W, H);
          if (recDay && recDay.loaded) {
            ctx.save();
            ctx.globalAlpha = tw.day;
            drawCroppedFull(ctx, recDay, W, H);
            ctx.restore();
          }
        } else {
          // Exact Dusk <-> Night blend
          if (recNight && recNight.loaded) drawCroppedFull(ctx, recNight, W, H);
          if (recDusk.loaded && tw.dusk > 0.005) {
            ctx.save();
            ctx.globalAlpha = tw.dusk;
            drawCroppedFull(ctx, recDusk, W, H);
            ctx.restore();
          }
        }
      } else {
        // Windows with Day + Night keyframes (smooth crossfade + warm dusk horizon shader in Layer 0.5)
        if (recNight && recNight.loaded) drawCroppedFull(ctx, recNight, W, H);
        const dayBlend = Math.min(1, tw.day + tw.dusk * 0.55);
        if (recDay && recDay.loaded && dayBlend > 0.005) {
          ctx.save();
          ctx.globalAlpha = dayBlend;
          drawCroppedFull(ctx, recDay, W, H);
          ctx.restore();
        }
      }

      renderWindowAtmosphere(ctx, city, preset, W, H, tSec, dt, tw, wKind);
    }

    // Layer 1: Main Room & Character Art (with Throw / Happy reaction swaps!)
    if (a.pose !== "base" && tSec > a.poseUntil) a.pose = "base";
    let artName = preset.file;
    if (preset.hasReact && a.pose === "throw") {
      const r = getSceneImg(preset.file + "_throw");
      if (r && r.loaded) artName = preset.file + "_throw";
    } else if (preset.hasReact && a.pose === "happy") {
      const r = getSceneImg(preset.file + "_happy");
      if (r && r.loaded) artName = preset.file + "_happy";
    }
    drawCroppedFull(ctx, getSceneImg(artName), W, H);

    // Outdoor scene atmospheric time-of-day glaze & live weather overlay
    if (preset.outdoor) {
      ctx.save();
      if (tw.night > 0.15) {
        ctx.fillStyle = `rgba(18, 28, 56, ${(0.34 * tw.night).toFixed(3)})`;
        ctx.fillRect(0, 0, W, H);
      } else if (tw.dusk > 0.15) {
        ctx.fillStyle = `rgba(244, 152, 92, ${(0.16 * tw.dusk).toFixed(3)})`;
        ctx.fillRect(0, 0, W, H);
      }
      if (wKind === "overcast") { ctx.fillStyle = "rgba(120, 134, 150, 0.22)"; ctx.fillRect(0, 0, W, H); }
      else if (wKind === "fog") { ctx.fillStyle = "rgba(215, 225, 236, 0.34)"; ctx.fillRect(0, 0, W, H); }
      else if (wKind === "storm") { ctx.fillStyle = "rgba(32, 42, 62, 0.36)"; ctx.fillRect(0, 0, W, H); }
      ctx.restore();
    }

    // Layer 1.5a: Pixel-Locked Organic Eye Blink (disabled during Sleep & reactions)
    if (preset.blink && !preset.sleep && a.pose === "base") {
      if (tSec >= a.blinkNext) {
        a.blinkUntil = tSec + 0.13;
        if (!a.doubleBlink && Math.random() < 0.22) {
          a.doubleBlink = true;
          a.blinkNext = tSec + 0.26;
        } else {
          a.doubleBlink = false;
          a.blinkNext = tSec + 2.8 + Math.random() * 3.4;
        }
      }
      if (tSec < a.blinkUntil) {
        const bRec = getBlinkImg(preset.file);
        if (bRec && bRec.loaded) {
          const bw = (bRec.img.width / CROP_W) * W;
          const bh = (bRec.img.height / CROP_H) * H;
          const bx = normX(preset.blink[0], W) - bw / 2;
          const by = normY(preset.blink[1], H) - bh / 2;
          ctx.drawImage(bRec.img, bx, by, bw, bh);
        }
      }
    }

    // Layer 1.5b: Breathing Ambient Warm Glow
    if (preset.glow) {
      const [gx, gy, gr, gCol] = preset.glow;
      const cx = normX(gx, W);
      const cy = normY(gy, H);
      const rad = gr * W * (0.94 + 0.08 * Math.sin(tSec * 1.45 + (city === "sg" ? 1.7 : 0)));
      const grad = ctx.createRadialGradient(cx, cy, 0, cx, cy, rad);
      grad.addColorStop(0, gCol);
      grad.addColorStop(1, "rgba(255,220,160,0)");
      ctx.save();
      ctx.globalCompositeOperation = "screen";
      ctx.fillStyle = grad;
      ctx.beginPath();
      ctx.arc(cx, cy, rad, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
    }

    // Layer 1.5c: Rising Coffee Steam (Office Work)
    if (preset.steam && FX.steam.loaded) {
      const sx = normX(preset.steam[0], W);
      const sy = normY(preset.steam[1], H);
      for (let i = 0; i < 2; i++) {
        const p = (tSec * 0.42 + i * 0.5) % 1;
        const alpha = Math.sin(p * Math.PI) * 0.48;
        const sw = W * (0.042 + p * 0.025);
        const sh = sw * (FX.steam.img.height / FX.steam.img.width);
        ctx.save();
        ctx.globalAlpha = alpha;
        ctx.drawImage(FX.steam.img, sx + Math.sin(p * 5 + i) * W * 0.008 - sw / 2, sy - p * H * 0.095 - sh / 2, sw, sh);
        ctx.restore();
      }
    }

    // Layer 1.5d: Drifting Golden Sleep Zzz
    if (preset.sleep && preset.zzz && FX.zzz.loaded) {
      const zx = normX(preset.zzz[0], W);
      const zy = normY(preset.zzz[1], H);
      for (let i = 0; i < 3; i++) {
        const p = (tSec * 0.34 + i / 3) % 1;
        const alpha = Math.sin(p * Math.PI) * 0.92;
        const size = W * (0.032 + p * 0.024);
        const dx = Math.sin(p * Math.PI * 2 + i) * W * 0.018 + p * W * 0.025;
        const dy = -p * H * 0.16;
        ctx.save();
        ctx.globalAlpha = alpha;
        ctx.drawImage(FX.zzz.img, zx + dx - size / 2, zy + dy - size / 2, size, size);
        ctx.restore();
      }
    }

    // Layer 1.5e: Gentle Sunlight Dust Motes (non-sleep indoor rooms)
    if (!preset.sleep && !preset.outdoor) {
      ctx.save();
      for (const m of anim.motes) {
        const mx = (m.x + Math.sin(tSec * m.spd + m.phase) * 0.025) * W;
        const my = (m.y + Math.cos(tSec * m.spd * 0.8 + m.phase) * 0.02) * H;
        const aMote = 0.12 + 0.16 * (0.5 + 0.5 * Math.sin(tSec * 1.4 + m.phase));
        ctx.fillStyle = `rgba(255, 240, 204, ${aMote.toFixed(3)})`;
        ctx.beginPath();
        ctx.arc(mx, my, Math.max(1.2, W * 0.0028), 0, Math.PI * 2);
        ctx.fill();
      }
      ctx.restore();
    }

    // Layer 1.5f: Foreground Outdoor Weather (Rain / Snow / Storm)
    if (preset.outdoor) {
      if (wKind === "drizzle") renderRain(ctx, city === "hz" ? anim.rainHz : anim.rainSg, 16, 0.80, FULL_WIN, W, H, dt, true, false);
      else if (wKind === "rain") renderRain(ctx, city === "hz" ? anim.rainHz : anim.rainSg, 30, 1.05, FULL_WIN, W, H, dt, true, false);
      else if (wKind === "storm") renderRain(ctx, city === "hz" ? anim.rainHz : anim.rainSg, 44, 1.32, FULL_WIN, W, H, dt, true, true);
      else if (wKind === "snow") renderSnow(ctx, city === "hz" ? anim.snowHz : anim.snowSg, FULL_WIN, W, H, tSec, dt);
    }

    // Layer 2: Floating Heart Speech Bubble when poked / receiving plane
    if (tSec < a.bubbleUntil && FX.heartBubble.loaded) {
      const left = a.bubbleUntil - tSec;
      const bounce = left > 1.75 ? 1 + 0.22 * Math.sin((2.1 - left) * 14) : 1;
      const fade = Math.min(1, left * 2.5);
      const bx = normX(preset.bubble[0], W);
      const by = normY(preset.bubble[1], H) - Math.sin(tSec * 5) * H * 0.009;
      const bw = W * 0.095 * bounce;
      const bh = bw * (FX.heartBubble.img.height / FX.heartBubble.img.width);
      ctx.save();
      ctx.globalAlpha = fade;
      ctx.imageSmoothingEnabled = false;
      ctx.drawImage(FX.heartBubble.img, bx - bw / 2, by - bh / 2, bw, bh);
      ctx.restore();
    }
  }

  // ===== Stage-Level Coordinates Helper (maps room norm coords -> canvas-fx coords) =====
  function roomNormToStagePx(city, normPair) {
    const sr = stageEl.getBoundingClientRect();
    const cr = (city === "hz" ? cardHzEl : cardSgEl).getBoundingClientRect();
    const dpr = canvasFx.width / Math.max(1, sr.width);
    const localX = ((normPair[0] * SRC_W - CROP) / CROP_W) * cr.width;
    const localY = ((normPair[1] * SRC_H - CROP) / CROP_H) * cr.height;
    return {
      x: (cr.left - sr.left + localX) * dpr,
      y: (cr.top - sr.top + localY) * dpr,
      dpr,
    };
  }

  function spawnHeartBurst(city, count = 8, golden = false) {
    const preset = getPreset(city, store[city].scene, store[city].state);
    const origin = roomNormToStagePx(city, preset.char);
    const dpr = origin.dpr;
    for (let i = 0; i < count; i++) {
      const ang = -Math.PI / 2 + (Math.random() - 0.5) * 1.9;
      const spd = (55 + Math.random() * 85) * dpr;
      anim.particles.push({
        kind: golden ? "gold" : (i % 3 === 0 ? "sparkle" : "heart"),
        x: origin.x + (Math.random() - 0.5) * 26 * dpr,
        y: origin.y - 10 * dpr,
        vx: Math.cos(ang) * spd,
        vy: Math.sin(ang) * spd - 30 * dpr,
        size: (13 + Math.random() * 9) * dpr,
        life: 0,
        maxLife: 0.95 + Math.random() * 0.55,
      });
    }
  }

  function renderStageFx(tSec, dt) {
    const W = canvasFx.width;
    const H = canvasFx.height;
    ctxFx.clearRect(0, 0, W, H);
    const dpr = W / Math.max(1, stageEl.clientWidth);

    // 13:14 Golden Heartbeat Shower
    if (tSec < anim.celebrateUntil && tSec - anim.lastCelebrateSpawn > 0.14) {
      anim.lastCelebrateSpawn = tSec;
      for (let i = 0; i < 2; i++) {
        anim.particles.push({
          kind: Math.random() < 0.65 ? "gold" : "sparkle",
          x: (0.12 + Math.random() * 0.76) * W,
          y: H * (0.35 + Math.random() * 0.35),
          vx: (Math.random() - 0.5) * 38 * dpr,
          vy: -(65 + Math.random() * 75) * dpr,
          size: (14 + Math.random() * 11) * dpr,
          life: 0,
          maxLife: 1.5 + Math.random() * 0.6,
        });
      }
    }

    // 3-Stage Cross-City Paper Plane Choreography
    if (anim.plane) {
      const pl = anim.plane;
      const elapsed = tSec - pl.startTime;
      const fromCity = pl.from;
      const toCity = fromCity === "hz" ? "sg" : "hz";

      if (elapsed >= pl.windupDur) {
        const u = Math.min(1, (elapsed - pl.windupDur) / pl.flyDur);
        const ease = u < 0.5 ? 2 * u * u : 1 - Math.pow(-2 * u + 2, 2) / 2;

        const p0 = roomNormToStagePx(fromCity, getPreset(fromCity, store[fromCity].scene, store[fromCity].state).char);
        const p2 = roomNormToStagePx(toCity, getPreset(toCity, store[toCity].scene, store[toCity].state).char);
        const ctrlX = (p0.x + p2.x) * 0.5 + (fromCity === "hz" ? 95 : -95) * dpr;
        const ctrlY = (p0.y + p2.y) * 0.5;

        const mt = 1 - ease;
        const px = mt * mt * p0.x + 2 * mt * ease * ctrlX + ease * ease * p2.x;
        const py = mt * mt * p0.y + 2 * mt * ease * ctrlY + ease * ease * p2.y;
        const tx = 2 * mt * (ctrlX - p0.x) + 2 * ease * (p2.x - ctrlX);
        const ty = 2 * mt * (ctrlY - p0.y) + 2 * ease * (p2.y - ctrlY);
        const angle = Math.atan2(ty, tx);

        pl.trail.push({ x: px, y: py, t: tSec });
        if (pl.trail.length > 26) pl.trail.shift();

        // Sparkle trail dots
        ctxFx.save();
        for (let i = 0; i < pl.trail.length; i++) {
          const pt = pl.trail[i];
          const ratio = i / pl.trail.length;
          ctxFx.fillStyle = `rgba(255, 244, 214, ${(ratio * 0.78).toFixed(3)})`;
          ctxFx.beginPath();
          ctxFx.arc(pt.x, pt.y, (1.8 + ratio * 2.8) * dpr, 0, Math.PI * 2);
          ctxFx.fill();
        }
        ctxFx.restore();

        // Crisp folded paper plane vector + soft glow
        const scale = (1 + 0.25 * Math.sin(u * Math.PI)) * dpr;
        ctxFx.save();
        ctxFx.translate(px, py);
        ctxFx.rotate(angle);
        ctxFx.scale(scale, scale);
        ctxFx.shadowColor = "rgba(255, 214, 148, 0.85)";
        ctxFx.shadowBlur = 14;
        ctxFx.fillStyle = "#fffcf6";
        ctxFx.strokeStyle = "#8a5c44";
        ctxFx.lineWidth = 1.6;
        ctxFx.beginPath();
        ctxFx.moveTo(16, 0);
        ctxFx.lineTo(-13, -10);
        ctxFx.lineTo(-8, 0);
        ctxFx.lineTo(-13, 10);
        ctxFx.closePath();
        ctxFx.fill();
        ctxFx.stroke();
        ctxFx.beginPath();
        ctxFx.moveTo(16, 0);
        ctxFx.lineTo(-8, 0);
        ctxFx.strokeStyle = "rgba(182, 128, 98, 0.75)";
        ctxFx.stroke();
        ctxFx.restore();

        // Midpoint seam heart sparkle boost
        if (!pl.seamBoosted && u > 0.48) {
          pl.seamBoosted = true;
          for (let i = 0; i < 6; i++) {
            anim.particles.push({
              kind: "sparkle",
              x: W * 0.5 + (Math.random() - 0.5) * 18 * dpr,
              y: H * 0.5 + (Math.random() - 0.5) * 18 * dpr,
              vx: (Math.random() - 0.5) * 90 * dpr,
              vy: (Math.random() - 0.5) * 90 * dpr,
              size: 13 * dpr,
              life: 0,
              maxLife: 0.7,
            });
          }
        }

        // Arrival!
        if (u >= 1) {
          anim.plane = null;
          anim[toCity].pose = "happy";
          anim[toCity].poseUntil = tSec + 2.4;
          anim[toCity].bubbleUntil = tSec + 2.2;
          spawnHeartBurst(toCity, 10, false);
        }
      }
    }

    // Update & draw particles
    for (let i = anim.particles.length - 1; i >= 0; i--) {
      const p = anim.particles[i];
      p.life += dt;
      if (p.life >= p.maxLife) {
        anim.particles.splice(i, 1);
        continue;
      }
      p.x += p.vx * dt;
      p.y += p.vy * dt;
      p.vy += 45 * dpr * dt;
      const prog = p.life / p.maxLife;
      const alpha = prog < 0.2 ? prog / 0.2 : Math.max(0, 1 - (prog - 0.2) / 0.8);
      const rec = p.kind === "gold" ? FX.heartGold : (p.kind === "sparkle" ? FX.sparkle : FX.heart);
      ctxFx.save();
      ctxFx.globalAlpha = alpha;
      ctxFx.imageSmoothingEnabled = false;
      if (rec && rec.loaded) {
        ctxFx.drawImage(rec.img, p.x - p.size / 2, p.y - p.size / 2, p.size, p.size);
      } else {
        ctxFx.fillStyle = p.kind === "gold" ? "#f4be5c" : "#ee7460";
        ctxFx.beginPath();
        ctxFx.arc(p.x, p.y, p.size * 0.35, 0, Math.PI * 2);
        ctxFx.fill();
      }
      ctxFx.restore();
    }
  }

  function renderAmbientBackdrop(tSec, dt) {
    const W = canvasAmb.width;
    const H = canvasAmb.height;
    ctxAmb.clearRect(0, 0, W, H);
    const dpr = W / Math.max(1, window.innerWidth);
    for (const b of anim.ambientBokeh) {
      b.y = (b.y - b.vy * dt + 1) % 1;
      b.x = (b.x + b.vx * dt + 1) % 1;
      const a = 0.14 + 0.22 * (0.5 + 0.5 * Math.sin(tSec * 1.15 + b.phase));
      const x = b.x * W;
      const y = b.y * H;
      const r = b.r * dpr;
      const g = ctxAmb.createRadialGradient(x, y, 0, x, y, r * 2.4);
      g.addColorStop(0, `rgba(255, 228, 174, ${a.toFixed(3)})`);
      g.addColorStop(1, "rgba(255, 210, 140, 0)");
      ctxAmb.fillStyle = g;
      ctxAmb.beginPath();
      ctxAmb.arc(x, y, r * 2.4, 0, Math.PI * 2);
      ctxAmb.fill();
    }
  }

  // Main 60fps Loop
  let lastFrameMs = performance.now();
  function tick(nowMs) {
    const dt = Math.min(0.05, Math.max(0.001, (nowMs - lastFrameMs) / 1000));
    lastFrameMs = nowMs;
    const tSec = nowMs / 1000;

    if (document.visibilityState === "visible") {
      renderAmbientBackdrop(tSec, dt);
      renderRoom("hz", ctxHz, canvasHz, tSec, dt);
      renderRoom("sg", ctxSg, canvasSg, tSec, dt);
      renderStageFx(tSec, dt);
    }
    requestAnimationFrame(tick);
  }

  // ===== Actions: Launch Plane, Poke Room, Switch Scene/State =====
  function launchPaperPlane(fromCity, publishToCloud) {
    const nowSec = performance.now() / 1000;
    const toCity = fromCity === "hz" ? "sg" : "hz";
    anim[fromCity].pose = "throw";
    anim[fromCity].poseUntil = nowSec + 1.05;
    anim.plane = { from: fromCity, startTime: nowSec, windupDur: 0.30, flyDur: 1.25, trail: [], seamBoosted: false };

    if (publishToCloud) {
      ensureLocalDailyRecords();
      store.dailyStats.planeCount = (store.dailyStats.planeCount || 0) + 1;
      localStorage.setItem("dc_daily_stats", JSON.stringify(store.dailyStats));
      updateHudUI();
      showToast(`✈️ 纸飞机正飞往${CITY_CONFIG[toCity].name}（今日第 ${store.dailyStats.planeCount} 架）`);
      pushPatchToWorker({ plane: true });
    } else {
      showToast(`✈️ 收到来自${CITY_CONFIG[fromCity].name}的纸飞机！`);
    }
  }

  function triggerPoke(targetCity, publishToCloud) {
    const nowSec = performance.now() / 1000;
    anim[targetCity].pose = "happy";
    anim[targetCity].poseUntil = nowSec + 2.0;
    anim[targetCity].bubbleUntil = nowSec + 2.0;
    spawnHeartBurst(targetCity, 8, false);

    if (publishToCloud) {
      ensureLocalDailyRecords();
      store.dailyStats.pokeCount = (store.dailyStats.pokeCount || 0) + 1;
      localStorage.setItem("dc_daily_stats", JSON.stringify(store.dailyStats));
      updateHudUI();
      const targetName = targetCity === store.role ? "自己" : `${CITY_CONFIG[targetCity].name}的 TA`;
      showToast(`💕 轻轻戳了戳${targetName}（今日第 ${store.dailyStats.pokeCount} 次）`);
      pushPatchToWorker({ poke: true });
    } else {
      const fromCity = targetCity === "hz" ? "sg" : "hz";
      showToast(`💕 ${CITY_CONFIG[fromCity].name}的 TA 戳了戳你~`);
    }
  }

  function trigger1314Celebration(openCard = true) {
    const nowSec = performance.now() / 1000;
    anim.celebrateUntil = nowSec + 3.6;
    anim.hz.pose = "happy";
    anim.hz.poseUntil = nowSec + 3.0;
    anim.hz.bubbleUntil = nowSec + 2.6;
    anim.sg.pose = "happy";
    anim.sg.poseUntil = nowSec + 3.0;
    anim.sg.bubbleUntil = nowSec + 2.6;
    spawnHeartBurst("hz", 9, true);
    spawnHeartBurst("sg", 9, true);

    if (openCard) {
      const t = getUtc8Parts();
      const ann = store.anniversary || {};
      const together = daysBetween(ann.startDate, t.dateStr);
      const meetLeft = daysBetween(t.dateStr, ann.nextMeetDate);
      const meta = [];
      if (together !== null && together >= 0) meta.push(`在一起第 ${together + 1} 天`);
      if (meetLeft !== null && meetLeft >= 0) meta.push(meetLeft === 0 ? "今天见面啦!" : `距见面 ${meetLeft} 天`);
      meta.push("杭州 ↔ 新加坡 3,580 km");
      document.getElementById("c1314-meta").textContent = meta.join(" · ");
      const quote = (ann.custom1314Msg && ann.custom1314Msg.trim())
        ? ann.custom1314Msg.trim()
        : ROMANTIC_1314_QUOTES[Math.abs(t.dayNum) % ROMANTIC_1314_QUOTES.length];
      document.getElementById("c1314-quote").textContent = quote;
      openModal("celebration-1314");
    }
  }

  // ===== UI Synchronization =====
  function updateHudUI() {
    ensureLocalDailyRecords();
    const isHz = store.role === "hz";
    const hzStateStr = getSceneStateLabel("hz", store.hz.scene, store.hz.state);
    const sgStateStr = getSceneStateLabel("sg", store.sg.scene, store.sg.state);

    const hzW = store.weather.hz.temp !== null ? `${store.weather.hz.temp}° ${store.weather.hz.icon || ""}`.trim() : "实时天气";
    const sgW = store.weather.sg.temp !== null ? `${store.weather.sg.temp}° ${store.weather.sg.icon || ""}`.trim() : "实时天气";
    document.getElementById("top-weather-line").textContent = `杭州 ${hzW}  ·  新加坡 ${sgW}`;
    document.getElementById("top-sub-line").textContent = "相距 3,580 km · 轻点房间戳一戳 TA";

    // Identity chip
    const roleBtn = document.getElementById("btn-role-switch");
    roleBtn.classList.toggle("is-sg", !isHz);
    document.getElementById("role-chip-text").textContent = isHz ? "我 · 杭州" : "我 · 新加坡";
    document.getElementById("role-chip-avatar").src = isHz ? "assets/scenes/portrait_hz.webp" : "assets/scenes/portrait_sg.webp";

    // Room overlay tags & ownership
    document.getElementById("tag-state-hz").textContent = hzStateStr;
    document.getElementById("tag-state-sg").textContent = sgStateStr;

    const ownerHz = document.getElementById("owner-hz");
    const ownerSg = document.getElementById("owner-sg");
    ownerHz.textContent = isHz ? "我" : "TA";
    ownerHz.className = "owner-badge " + (isHz ? "owner-me" : "owner-ta");
    ownerSg.textContent = isHz ? "TA" : "我";
    ownerSg.className = "owner-badge " + (isHz ? "owner-ta" : "owner-me");

    // Sticky note chip on the room where note was sent or partner room
    const chipHz = document.getElementById("note-chip-hz");
    const chipSg = document.getElementById("note-chip-sg");
    chipHz.classList.add("hidden");
    chipSg.classList.add("hidden");
    if (store.note && store.note.text) {
      const targetChip = store.note.from === "sg" ? chipHz : chipSg;
      targetChip.textContent = `📝 ${store.note.text}`;
      targetChip.classList.remove("hidden");
    }

    // Bottom dock plane button & calendar mood dot
    const planeBtn = document.getElementById("btn-send-plane");
    planeBtn.classList.toggle("to-hz", !isHz);
    document.getElementById("plane-btn-label").textContent = isHz ? "给新加坡" : "给杭州";

    const todayStr = getUtc8Parts().dateStr;
    const todayRec = store.moodCalendar && store.moodCalendar[todayStr];
    const hasMyTodayMood = Boolean(todayRec && todayRec[store.role]);
    const calDot = document.getElementById("dock-mood-dot");
    if (calDot) calDot.classList.toggle("hidden", hasMyTodayMood);

    updateLovePillAndCountdowns();
  }

  function updateLovePillAndCountdowns() {
    ensureLocalDailyRecords();
    const t = getUtc8Parts();
    const ann = store.anniversary || {};
    const together = daysBetween(ann.startDate, t.dateStr);
    const meetLeft = daysBetween(t.dateStr, ann.nextMeetDate);

    const parts = [];
    if (together !== null && together >= 0) parts.push(`在一起 ${together + 1} 天`);
    if (meetLeft !== null && meetLeft >= 0) parts.push(meetLeft === 0 ? "今天见面!" : `距见面 ${meetLeft} 天`);
    const pc = store.dailyStats.planeCount || 0;
    const pk = store.dailyStats.pokeCount || 0;
    parts.push(`✈️ ${pc} · 💕 ${pk}`);

    document.getElementById("love-pill-text").textContent = parts.join(" · ");
    document.getElementById("sync-dot").classList.toggle("online", store.online);
    document.getElementById("stat-plane-num").textContent = String(pc);
    document.getElementById("stat-poke-num").textContent = String(pk);

    const nowSec = t.hh * 3600 + t.mm * 60 + t.ss;
    let diff = (13 * 3600 + 14 * 60) - nowSec;
    if (diff < 0) diff += 86400;
    const dh = Math.floor(diff / 3600), dm = Math.floor((diff % 3600) / 60);
    const isNow = t.hh === 13 && t.mm === 14;
    document.getElementById("love-pill-badge").textContent = isNow ? "💕 13:14!" : "13:14";
    const cdEl = document.getElementById("next-1314-countdown");
    if (cdEl) {
      cdEl.textContent = isNow
        ? "💕 正是 13:14 心动时刻！"
        : `距离下一次 13:14 心动提醒还有 ${dh} 小时 ${dm} 分钟（每晚 23:00 自动推送明日天气）`;
    }

    if (isNow) {
      const key = "dc_1314_shown_" + t.dateStr;
      if (!localStorage.getItem(key)) {
        localStorage.setItem(key, "1");
        trigger1314Celebration(true);
      }
    }
  }

  // ===== Scene & State Switcher Sheet =====
  function renderSceneSheet() {
    const city = store.role;
    const cfg = CITY_CONFIG[city];
    const cur = store[city];
    const isHz = city === "hz";

    document.getElementById("scene-sheet-title").textContent = `切换${cfg.name}的场景与状态`;
    const tabsEl = document.getElementById("scene-tabs");
    tabsEl.innerHTML = "";

    cfg.scenes.forEach((sc) => {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "seg-btn" + (sc.id === cur.scene ? ` active ${isHz ? "hz-accent" : "sg-accent"}` : "");
      btn.textContent = sc.label;
      btn.addEventListener("click", () => {
        cur.scene = sc.id;
        if (!sc.states.some((x) => x.id === cur.state)) cur.state = sc.states[0].id;
        saveMySceneStateAndSync();
        renderSceneSheet();
      });
      tabsEl.appendChild(btn);
    });

    const activeScene = cfg.scenes.find((s) => s.id === cur.scene) || cfg.scenes[0];
    const gridEl = document.getElementById("state-grid");
    gridEl.innerHTML = "";
    activeScene.states.forEach((st) => {
      const card = document.createElement("button");
      card.type = "button";
      const isAct = st.id === cur.state;
      card.className = "state-card" + (isAct ? (isHz ? " active-hz" : " active-sg") : "");
      card.innerHTML = `<span class="state-emoji">${st.emoji}</span><div><div class="state-meta-name">${st.label}</div><div class="state-meta-desc">${st.desc}</div></div>`;
      card.addEventListener("click", () => {
        cur.state = st.id;
        saveMySceneStateAndSync();
        renderSceneSheet();
        showToast(`已切换：${cfg.name} · ${getSceneStateLabel(city, cur.scene, cur.state)}`);
        setTimeout(closeAllModals, 160);
      });
      gridEl.appendChild(card);
    });

    document.getElementById("state-tip").textContent = activeScene.states.length === 1
      ? "当前户外场景为固定悠闲漫步姿态"
      : "点击卡片即可实时切换，对方手机也会同步更新 ✨";
  }

  function saveMySceneStateAndSync() {
    const city = store.role;
    const cur = store[city];
    localStorage.setItem(`bh_${city}_scene`, String(cur.scene));
    localStorage.setItem(`bh_${city}_state`, String(cur.state));
    preloadPreset(getPreset(city, cur.scene, cur.state));
    updateHudUI();
    pushPatchToWorker({ myState: { scene: cur.scene, state: cur.state } });
  }

  // ===== Daily Question & Sticky Note Sheet =====
  function renderDailyQuestionUI() {
    ensureLocalDailyRecords();
    const dq = store.dailyQuestion;
    document.getElementById("dq-date-label").textContent = `今日一问 · ${dq.date}`;
    document.getElementById("dq-question-text").textContent = DAILY_QUESTIONS[dq.questionIndex % DAILY_QUESTIONS.length];

    const isHz = store.role === "hz";
    const myAns = isHz ? dq.hzAnswer : dq.sgAnswer;
    const taAns = isHz ? dq.sgAnswer : dq.hzAnswer;
    const bothDone = Boolean(dq.hzAnswer && dq.sgAnswer);

    document.getElementById("dq-my-label").textContent = isHz
      ? "杭州的回答（两人都答完同时揭晓）"
      : "新加坡的回答（两人都答完同时揭晓）";
    document.getElementById("dq-answer-input").value = myAns || "";

    const statusEl = document.getElementById("dq-reveal-status");
    if (bothDone) statusEl.textContent = "🔓 双人答案已解锁！快看看 TA 写了什么~";
    else if (myAns && !taAns) statusEl.textContent = "🔒 你已提交！等待 TA 回答后自动解锁彼此答案 ✨";
    else if (!myAns && taAns) statusEl.textContent = "💌 TA 已经回答好啦，等你写完立刻解锁！";
    else statusEl.textContent = "🎁 盲盒未开启：抢先写下你的回答吧~";

    const hzEl = document.getElementById("dq-hz-ans");
    const sgEl = document.getElementById("dq-sg-ans");
    hzEl.classList.remove("locked");
    sgEl.classList.remove("locked");

    if (bothDone) {
      hzEl.textContent = dq.hzAnswer;
      sgEl.textContent = dq.sgAnswer;
    } else {
      hzEl.textContent = dq.hzAnswer ? (isHz ? dq.hzAnswer : "已封存，等你回答后解锁") : "尚未回答";
      sgEl.textContent = dq.sgAnswer ? (!isHz ? dq.sgAnswer : "已封存，等你回答后解锁") : "尚未回答";
      if (!isHz && dq.hzAnswer) hzEl.classList.add("locked");
      if (isHz && dq.sgAnswer) sgEl.classList.add("locked");
    }
  }

  function renderLove1314UI() {
    document.getElementById("ann-start-date").value = store.anniversary.startDate || "";
    document.getElementById("ann-meet-date").value = store.anniversary.nextMeetDate || "";
    document.getElementById("ann-custom-msg").value = store.anniversary.custom1314Msg || "";
    document.getElementById("sync-room-code").value = store.roomCode || "hz-sg-1314";
    updateLovePillAndCountdowns();
    updateSyncStatusHint();
  }

  function updateSyncStatusHint() {
    const el = document.getElementById("sync-status-hint");
    if (!el) return;
    const pHz = store.pushStatus.hz ? "✅杭州已开推送" : "⏳杭州未开推送";
    const pSg = store.pushStatus.sg ? "✅新加坡已开推送" : "⏳新加坡未开推送";
    el.textContent = store.online
      ? `🟢 已联机房间 [${store.roomCode}] · ${pHz} / ${pSg}（内置每天 13:14 心动 + 每晚 23:00 明日天气推送）`
      : "🟡 正在连接双城同步服务...";
  }

  // ===== Unified Couple Mood Calendar =====
  const calState = {
    year: new Date(Date.now() + 8 * 3600 * 1000).getUTCFullYear(),
    month: new Date(Date.now() + 8 * 3600 * 1000).getUTCMonth(), // 0-based
    selectedDate: getUtc8Parts().dateStr,
  };

  function pad2(n) { return String(n).padStart(2, "0"); }

  function renderCalendarSheet() {
    const todayStr = getUtc8Parts().dateStr;
    document.getElementById("cal-month-title").textContent = `${calState.year}年${calState.month + 1}月`;

    const firstDow = new Date(Date.UTC(calState.year, calState.month, 1)).getUTCDay();
    const daysInMonth = new Date(Date.UTC(calState.year, calState.month + 1, 0)).getUTCDate();
    const gridEl = document.getElementById("cal-grid");
    gridEl.innerHTML = "";

    for (let i = 0; i < firstDow; i++) {
      const blank = document.createElement("div");
      blank.className = "cal-cell empty";
      gridEl.appendChild(blank);
    }

    const monthCounts = {};
    for (let d = 1; d <= daysInMonth; d++) {
      const dateStr = `${calState.year}-${pad2(calState.month + 1)}-${pad2(d)}`;
      const rec = (store.moodCalendar && store.moodCalendar[dateStr]) || {};
      const hzM = rec.hz && MOOD_MAP[rec.hz] ? MOOD_MAP[rec.hz] : null;
      const sgM = rec.sg && MOOD_MAP[rec.sg] ? MOOD_MAP[rec.sg] : null;

      if (hzM) monthCounts[hzM.key] = (monthCounts[hzM.key] || 0) + 1;
      if (sgM) monthCounts[sgM.key] = (monthCounts[sgM.key] || 0) + 1;

      const cell = document.createElement("button");
      cell.type = "button";
      const isToday = dateStr === todayStr;
      const isSelected = dateStr === calState.selectedDate;
      const isFuture = dateStr > todayStr;
      cell.className = "cal-cell"
        + (isToday ? " is-today" : "")
        + (isSelected ? " is-selected" : "")
        + (isFuture ? " future" : "");

      let badgesHtml = "";
      if (hzM || sgM) {
        const hzSlot = hzM
          ? `<span class="cal-slot"><span class="cal-slot-emoji">${hzM.emoji}</span><span class="cal-slot-bar hz"></span></span>`
          : `<span class="cal-slot"><span class="cal-slot-empty"></span></span>`;
        const sgSlot = sgM
          ? `<span class="cal-slot"><span class="cal-slot-emoji">${sgM.emoji}</span><span class="cal-slot-bar sg"></span></span>`
          : `<span class="cal-slot"><span class="cal-slot-empty"></span></span>`;
        badgesHtml = `<span class="cal-mood-pair">${hzSlot}${sgSlot}</span>`;
      } else if (isToday) {
        badgesHtml = `<span class="cal-today-tag">今</span>`;
      }

      cell.innerHTML = `<span class="cal-day-num">${d}</span><span class="cal-mood-badges">${badgesHtml}</span>`;
      cell.addEventListener("click", () => {
        calState.selectedDate = dateStr;
        renderCalendarSheet();
      });
      gridEl.appendChild(cell);
    }

    // Selected Day Detail + Today's 6-Mood Picker
    const sel = calState.selectedDate;
    const isSelToday = sel === todayStr;
    const selRec = (store.moodCalendar && store.moodCalendar[sel]) || {};
    const hzSel = selRec.hz && MOOD_MAP[selRec.hz] ? MOOD_MAP[selRec.hz] : null;
    const sgSel = selRec.sg && MOOD_MAP[selRec.sg] ? MOOD_MAP[selRec.sg] : null;

    const [sy, sm, sd] = sel.split("-").map(Number);
    document.getElementById("cal-picker-title").textContent = isSelToday
      ? `今天（${sm}月${sd}日）· 选择${CITY_CONFIG[store.role].name}的心情`
      : `${sy}年${sm}月${sd}日 的双城心情`;
    document.getElementById("cal-jump-today").classList.toggle("hidden", isSelToday);

    document.getElementById("cal-day-summary").innerHTML =
      `<div class="cal-person-pill cal-person-hz"><span class="cal-person-city">杭州</span><span>${hzSel ? `${hzSel.emoji} ${hzSel.label}` : "未记录"}</span></div>` +
      `<div class="cal-person-pill cal-person-sg"><span class="cal-person-city">新加坡</span><span>${sgSel ? `${sgSel.emoji} ${sgSel.label}` : "未记录"}</span></div>`;

    const moodGrid = document.getElementById("mood-grid");
    moodGrid.innerHTML = "";
    if (isSelToday) {
      moodGrid.classList.remove("hidden");
      const myCurMood = selRec[store.role] || "";
      MOODS.forEach((m) => {
        const btn = document.createElement("button");
        btn.type = "button";
        btn.className = "mood-btn" + (myCurMood === m.key ? " active" : "");
        btn.innerHTML = `<span class="mood-btn-emoji">${m.emoji}</span><span class="mood-btn-label">${m.label}</span>`;
        btn.addEventListener("click", () => selectTodayMood(m.key));
        moodGrid.appendChild(btn);
      });
    } else {
      moodGrid.classList.add("hidden");
    }

    // Monthly Summary Strip
    const statsEl = document.getElementById("cal-month-stats");
    const chips = MOODS.filter((m) => monthCounts[m.key]).map((m) => `<span class="cal-stat-chip">${m.emoji} ${m.label} ×${monthCounts[m.key]}</span>`);
    statsEl.innerHTML = chips.length
      ? chips.join("")
      : `<span>本月还没有心情记录，点今天日期记下第一个吧 ✨</span>`;
  }

  async function selectTodayMood(moodKey) {
    const todayStr = getUtc8Parts().dateStr;
    store.moodCalendar = store.moodCalendar || {};
    const entry = Object.assign({ hz: "", sg: "" }, store.moodCalendar[todayStr] || {});
    entry[store.role] = moodKey;
    store.moodCalendar[todayStr] = entry;
    localStorage.setItem("bh_mood_calendar", JSON.stringify(store.moodCalendar));
    renderCalendarSheet();
    updateHudUI();
    const m = MOOD_MAP[moodKey];
    if (m) showToast(`${m.emoji} 已标记今天心情：${m.label}`);
    await pushPatchToWorker({ mood: { date: todayStr, mood: moodKey } });
  }

  // ===== Modals =====
  function openModal(id) {
    closeAllModals();
    const el = document.getElementById(id);
    if (el) el.classList.add("open");
  }

  function closeAllModals() {
    document.querySelectorAll(".sheet-backdrop").forEach((m) => m.classList.remove("open"));
  }

  document.querySelectorAll("[data-close]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const el = document.getElementById(btn.getAttribute("data-close"));
      if (el) el.classList.remove("open");
    });
  });

  document.querySelectorAll(".sheet-backdrop").forEach((backdrop) => {
    backdrop.addEventListener("click", (e) => {
      if (e.target === backdrop && (backdrop.id !== "role-modal" || store.hasPickedRole)) {
        backdrop.classList.remove("open");
      }
    });
  });

  // ===== Live Open-Meteo Weather + Astronomical Sunrise/Sunset for HZ & SG =====
  function parseIsoHour(isoStr, fallbackH) {
    if (!isoStr || typeof isoStr !== "string") return fallbackH;
    const m = isoStr.match(/T(\d{2}):(\d{2})/);
    if (!m) return fallbackH;
    return Number(m[1]) + Number(m[2]) / 60;
  }

  function classifyWeather(code, cloudCover) {
    if (code >= 95) return { kind: "storm", raining: true, icon: "⛈️" };
    if ((code >= 71 && code <= 77) || (code >= 85 && code <= 86)) return { kind: "snow", raining: false, icon: "❄️" };
    if ((code >= 61 && code <= 67) || (code >= 80 && code <= 82)) return { kind: "rain", raining: true, icon: "🌧️" };
    if (code >= 51 && code <= 57) return { kind: "drizzle", raining: true, icon: "🌦️" };
    if (code === 45 || code === 48) return { kind: "fog", raining: false, icon: "🌫️" };
    if (code === 3 || cloudCover >= 82) return { kind: "overcast", raining: false, icon: "☁️" };
    if (code === 1 || code === 2 || cloudCover >= 30) return { kind: "partly", raining: false, icon: "🌤️" };
    return { kind: "clear", raining: false, icon: "☀️" };
  }

  async function fetchCityWeather(city, lat, lon) {
    try {
      const tz = city === "hz" ? "Asia%2FShanghai" : "Asia%2FSingapore";
      const url = `https://api.open-meteo.com/v1/forecast?latitude=${lat}&longitude=${lon}&current=temperature_2m,weather_code,cloud_cover&daily=sunrise,sunset&timezone=${tz}&forecast_days=1`;
      const res = await fetch(url);
      if (!res.ok) return;
      const data = await res.json();
      const cur = data.current || {};
      const daily = data.daily || {};
      const code = Number(cur.weather_code ?? 0);
      const cloudCover = Number(cur.cloud_cover ?? 25);
      const meta = classifyWeather(code, cloudCover);
      const fallbackSr = city === "hz" ? 6.85 : 7.05;
      const fallbackSs = city === "hz" ? 17.15 : 19.05;
      store.weather[city] = {
        temp: cur.temperature_2m != null ? Math.round(Number(cur.temperature_2m)) : null,
        raining: meta.raining,
        kind: meta.kind,
        cloudCover,
        icon: meta.icon,
        sunriseH: parseIsoHour(daily.sunrise && daily.sunrise[0], fallbackSr),
        sunsetH: parseIsoHour(daily.sunset && daily.sunset[0], fallbackSs),
      };
      updateHudUI();
    } catch (_) {}
  }

  function refreshWeather() {
    fetchCityWeather("hz", "30.2741", "120.1551");
    fetchCityWeather("sg", "1.3521", "103.8198");
  }

  // ===== Cloudflare Worker Real-Time Two-Phone Sync =====
  async function pushPatchToWorker(patch) {
    try {
      const res = await fetch(`${store.workerUrl}/api/sync?room=${encodeURIComponent(store.roomCode)}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(Object.assign({ role: store.role }, patch)),
      });
      if (!res.ok) return false;
      const data = await res.json();
      store.online = true;
      applyServerSnapshot(data, true);
      return true;
    } catch (_) {
      store.online = false;
      updateSyncStatusHint();
      return false;
    }
  }

  async function pollWorkerState(isInitial) {
    try {
      const res = await fetch(`${store.workerUrl}/api/state?room=${encodeURIComponent(store.roomCode)}`);
      if (!res.ok) return false;
      const data = await res.json();
      store.online = true;
      applyServerSnapshot(data, Boolean(isInitial));
      return true;
    } catch (_) {
      store.online = false;
      updateSyncStatusHint();
      return false;
    }
  }

  function applyServerSnapshot(data, suppressAnimations) {
    if (!data) return;
    if (data.pushStatus) store.pushStatus = data.pushStatus;
    if (data.anniversary && (data.anniversary.startDate || data.anniversary.nextMeetDate || data.anniversary.custom1314Msg)) {
      store.anniversary = data.anniversary;
      localStorage.setItem("dc_anniversary", JSON.stringify(store.anniversary));
    }
    if (data.dailyQuestion) {
      store.dailyQuestion = data.dailyQuestion;
      localStorage.setItem("dc_daily_q", JSON.stringify(store.dailyQuestion));
      if (document.getElementById("daily-modal").classList.contains("open")) renderDailyQuestionUI();
    }
    if (data.dailyStats) {
      store.dailyStats = data.dailyStats;
      localStorage.setItem("dc_daily_stats", JSON.stringify(store.dailyStats));
    }
    if (data.moodCalendar && typeof data.moodCalendar === "object") {
      store.moodCalendar = data.moodCalendar;
      localStorage.setItem("bh_mood_calendar", JSON.stringify(store.moodCalendar));
      if (document.getElementById("calendar-modal").classList.contains("open")) renderCalendarSheet();
    }

    const partner = store.role === "hz" ? "sg" : "hz";
    const pData = data[partner];
    if (pData && typeof pData.scene === "number" && typeof pData.state === "number") {
      if (store[partner].scene !== pData.scene || store[partner].state !== pData.state) {
        store[partner].scene = pData.scene;
        store[partner].state = pData.state;
        localStorage.setItem(`bh_${partner}_scene`, String(pData.scene));
        localStorage.setItem(`bh_${partner}_state`, String(pData.state));
        preloadPreset(getPreset(partner, pData.scene, pData.state));
      }
    }

    if (data.lastPlane && data.lastPlane.id > store.lastSeenPlaneId) {
      store.lastSeenPlaneId = data.lastPlane.id;
      localStorage.setItem("dc_last_plane_id", String(store.lastSeenPlaneId));
      if (!suppressAnimations && data.lastPlane.from === partner) {
        launchPaperPlane(partner, false);
      }
    }

    if (data.lastPoke && data.lastPoke.id > store.lastSeenPokeId) {
      store.lastSeenPokeId = data.lastPoke.id;
      localStorage.setItem("dc_last_poke_id", String(store.lastSeenPokeId));
      if (!suppressAnimations && data.lastPoke.from === partner) {
        triggerPoke(store.role, false);
      }
    }

    if (data.note && data.note.text) {
      store.note = data.note;
      localStorage.setItem("bh_note_obj", JSON.stringify(data.note));
      if (data.note.ts > store.lastSeenNoteTs) {
        store.lastSeenNoteTs = data.note.ts;
        localStorage.setItem("dc_last_note_ts", String(store.lastSeenNoteTs));
        if (!suppressAnimations && data.note.from === partner) {
          showToast(`📝 收到 TA 的便利贴：${data.note.text}`);
        }
      }
    }

    updateHudUI();
    updateSyncStatusHint();
  }

  // ===== ServiceWorker & iOS Native Web Push =====
  let swReg = null;
  if ("serviceWorker" in navigator && window.isSecureContext) {
    window.addEventListener("load", async () => {
      try {
        // Auto-purge legacy Unity WebGL caches once on upgrade to v3.0 pure WebApp
        if (localStorage.getItem("bh_webapp_migrated") !== "3.0.0") {
          localStorage.setItem("bh_webapp_migrated", "3.0.0");
          if ("caches" in window) {
            const keys = await caches.keys();
            await Promise.all(keys.filter((k) => !k.startsWith("BotHome-WebApp-3")).map((k) => caches.delete(k)));
          }
        }
        swReg = await navigator.serviceWorker.register("ServiceWorker.js");
        swReg.update().catch(() => {});
      } catch (_) {}
    });
    navigator.serviceWorker.addEventListener("message", (ev) => {
      if (ev.data && (ev.data.type === "BOTHOME_NOTIFICATION_CLICK" || ev.data.type === "DUALCITY_NOTIFICATION_CLICK")) {
        handleDeepLink(ev.data.url);
      }
    });
  }

  function urlBase64ToUint8Array(base64String) {
    const pad = "=".repeat((4 - (base64String.length % 4)) % 4);
    const b64 = (base64String + pad).replace(/-/g, "+").replace(/_/g, "/");
    const raw = atob(b64);
    const arr = new Uint8Array(raw.length);
    for (let i = 0; i < raw.length; i++) arr[i] = raw.charCodeAt(i);
    return arr;
  }

  function handleDeepLink(rawUrl) {
    try {
      const u = new URL(rawUrl || window.location.href);
      if (u.searchParams.get("trigger") === "1314") setTimeout(() => trigger1314Celebration(true), 350);
      else if (u.searchParams.get("open") === "daily") setTimeout(() => { renderDailyQuestionUI(); openModal("daily-modal"); }, 350);
      else if (u.searchParams.get("open") === "calendar") setTimeout(() => { openCalendarToToday(); }, 350);
    } catch (_) {}
  }

  // ===== Event Wiring =====
  function pickIdentity(role) {
    store.role = role;
    store.hasPickedRole = true;
    localStorage.setItem("dc_role", role);
    closeAllModals();
    updateHudUI();
    showToast(`当前身份：${CITY_CONFIG[role].name}`);
    pushPatchToWorker({ myState: { scene: store[role].scene, state: store[role].state } });
  }

  document.getElementById("pick-hz").addEventListener("click", () => pickIdentity("hz"));
  document.getElementById("pick-sg").addEventListener("click", () => pickIdentity("sg"));
  document.getElementById("btn-role-switch").addEventListener("click", () => openModal("role-modal"));

  document.getElementById("btn-open-scene").addEventListener("click", () => {
    renderSceneSheet();
    openModal("scene-modal");
  });

  function openCalendarToToday() {
    const t = getUtc8Parts();
    const [y, m] = t.dateStr.split("-").map(Number);
    calState.year = y;
    calState.month = m - 1;
    calState.selectedDate = t.dateStr;
    renderCalendarSheet();
    openModal("calendar-modal");
  }

  document.getElementById("btn-open-calendar").addEventListener("click", openCalendarToToday);
  document.getElementById("cal-jump-today").addEventListener("click", () => {
    const t = getUtc8Parts();
    const [y, m] = t.dateStr.split("-").map(Number);
    calState.year = y;
    calState.month = m - 1;
    calState.selectedDate = t.dateStr;
    renderCalendarSheet();
  });
  document.getElementById("cal-prev-month").addEventListener("click", () => {
    calState.month -= 1;
    if (calState.month < 0) { calState.month = 11; calState.year -= 1; }
    renderCalendarSheet();
  });
  document.getElementById("cal-next-month").addEventListener("click", () => {
    calState.month += 1;
    if (calState.month > 11) { calState.month = 0; calState.year += 1; }
    renderCalendarSheet();
  });

  document.getElementById("btn-send-plane").addEventListener("click", () => {
    launchPaperPlane(store.role, true);
  });

  document.getElementById("btn-open-daily").addEventListener("click", () => {
    renderDailyQuestionUI();
    openModal("daily-modal");
    document.getElementById("tab-daily-q").click();
  });

  document.getElementById("love-pill").addEventListener("click", () => {
    renderLove1314UI();
    openModal("love1314-modal");
  });

  document.getElementById("btn-seam-heart").addEventListener("click", () => {
    trigger1314Celebration(true);
  });

  cardHzEl.addEventListener("click", (e) => {
    if (e.target.closest(".note-chip")) return;
    triggerPoke("hz", true);
  });
  cardSgEl.addEventListener("click", (e) => {
    if (e.target.closest(".note-chip")) return;
    triggerPoke("sg", true);
  });

  ["note-chip-hz", "note-chip-sg"].forEach((id) => {
    document.getElementById(id).addEventListener("click", () => {
      document.getElementById("note-input").value = (store.note && store.note.text) || "";
      openModal("daily-modal");
      document.getElementById("tab-daily-note").click();
    });
  });

  // Daily Modal Tabs & Submissions
  document.getElementById("tab-daily-q").addEventListener("click", () => {
    document.getElementById("tab-daily-q").classList.add("active");
    document.getElementById("tab-daily-note").classList.remove("active");
    document.getElementById("pane-daily-q").style.display = "block";
    document.getElementById("pane-daily-note").style.display = "none";
    renderDailyQuestionUI();
  });
  document.getElementById("tab-daily-note").addEventListener("click", () => {
    document.getElementById("tab-daily-note").classList.add("active");
    document.getElementById("tab-daily-q").classList.remove("active");
    document.getElementById("pane-daily-q").style.display = "none";
    document.getElementById("pane-daily-note").style.display = "block";
  });

  document.getElementById("dq-submit-btn").addEventListener("click", async () => {
    const val = document.getElementById("dq-answer-input").value.trim();
    if (!val) { showToast("先写一句话再封存盲盒呀~"); return; }
    ensureLocalDailyRecords();
    if (store.role === "hz") store.dailyQuestion.hzAnswer = val;
    else store.dailyQuestion.sgAnswer = val;
    localStorage.setItem("dc_daily_q", JSON.stringify(store.dailyQuestion));
    renderDailyQuestionUI();
    await pushPatchToWorker({ dailyAnswer: val });
    const both = Boolean(store.dailyQuestion.hzAnswer && store.dailyQuestion.sgAnswer);
    showToast(both ? "🔓 双人今日一问已解锁！" : "💌 回答已封存，等 TA 解锁~");
    if (both) {
      spawnHeartBurst("hz", 10, true);
      spawnHeartBurst("sg", 10, true);
    }
  });

  document.getElementById("note-confirm").addEventListener("click", async () => {
    const text = document.getElementById("note-input").value.trim();
    closeAllModals();
    if (!text) return;
    store.note = { text, from: store.role, ts: Date.now() };
    localStorage.setItem("bh_note_obj", JSON.stringify(store.note));
    updateHudUI();
    showToast(`📝 便利贴已贴好：${text}`);
    await pushPatchToWorker({ note: text });
  });

  // 13:14 & Push Hub Buttons
  document.getElementById("btn-preview-1314").addEventListener("click", () => {
    closeAllModals();
    trigger1314Celebration(true);
  });

  document.getElementById("c1314-close-btn").addEventListener("click", closeAllModals);
  document.getElementById("c1314-plane-btn").addEventListener("click", () => {
    closeAllModals();
    launchPaperPlane(store.role, true);
  });
  document.getElementById("c1314-daily-btn").addEventListener("click", () => {
    closeAllModals();
    renderDailyQuestionUI();
    openModal("daily-modal");
  });

  document.getElementById("btn-save-ann").addEventListener("click", async () => {
    store.anniversary = {
      startDate: document.getElementById("ann-start-date").value || "",
      nextMeetDate: document.getElementById("ann-meet-date").value || "",
      custom1314Msg: document.getElementById("ann-custom-msg").value.trim(),
    };
    localStorage.setItem("dc_anniversary", JSON.stringify(store.anniversary));
    updateLovePillAndCountdowns();
    await pushPatchToWorker({ anniversary: store.anniversary });
    showToast("💕 纪念日与 13:14 设置已同步保存！");
  });

  document.getElementById("btn-save-sync").addEventListener("click", async () => {
    store.roomCode = document.getElementById("sync-room-code").value.trim() || "hz-sg-1314";
    localStorage.setItem("dc_room_code", store.roomCode);
    const ok = await pollWorkerState(true);
    showToast(ok ? "🟢 双机云端同步成功！" : "连接中，请稍后重试");
  });

  document.getElementById("btn-enable-push").addEventListener("click", async () => {
    const isStandalone = window.matchMedia("(display-mode: standalone)").matches || window.navigator.standalone === true;
    if (!("Notification" in window) || !("PushManager" in window)) {
      showToast(isStandalone ? "当前浏览器暂不支持 Web Push" : "请先在 Safari 点「分享 → 添加到主屏幕」，再从桌面图标打开开启推送！");
      return;
    }
    try {
      const perm = await Notification.requestPermission();
      if (perm !== "granted") {
        showToast("未获得通知权限，请在 iPhone 设置 → 通知里允许 BotHome2.0");
        return;
      }
      const reg = swReg || (await navigator.serviceWorker.ready);
      const keyRes = await fetch(`${store.workerUrl}/api/vapid-public-key`);
      const keyJson = await keyRes.json();
      if (!keyJson.publicKey) { showToast("服务端推送密钥未配置"); return; }
      let sub = await reg.pushManager.getSubscription();
      if (!sub) {
        sub = await reg.pushManager.subscribe({
          userVisibleOnly: true,
          applicationServerKey: urlBase64ToUint8Array(keyJson.publicKey),
        });
      }
      const subRes = await fetch(`${store.workerUrl}/api/push/subscribe?room=${encodeURIComponent(store.roomCode)}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ role: store.role, subscription: sub.toJSON() }),
      });
      const subData = await subRes.json();
      if (subData.ok) {
        store.pushStatus = subData.pushStatus || store.pushStatus;
        updateSyncStatusHint();
        showToast("🔔 已开启 13:14 心动提醒 & 每晚 23:00 明日天气推送！");
      }
    } catch (e) {
      showToast("开启推送失败: " + (e.message || e));
    }
  });

  document.getElementById("btn-test-push").addEventListener("click", async () => {
    try {
      const res = await fetch(`${store.workerUrl}/api/push/test1314?room=${encodeURIComponent(store.roomCode)}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ role: store.role }),
      });
      const data = await res.json();
      const r = data.results && data.results[store.role];
      if (r && r.ok) showToast("🔔 测试推送已发出！留意锁屏通知");
      else showToast("请先点下方「开启 iOS 锁屏推送」");
    } catch (_) {
      showToast("测试推送请求失败");
    }
  });

  // ===== Boot Instantly (<0.3s!) =====
  preloadCurrentRoomsFirst();
  layoutStage();
  updateHudUI();
  refreshWeather();
  pollWorkerState(true);
  handleDeepLink(window.location.href);
  if (!store.hasPickedRole) openModal("role-modal");

  setInterval(updateLovePillAndCountdowns, 1000);
  setInterval(refreshWeather, 10 * 60 * 1000);
  setInterval(() => { if (document.visibilityState === "visible") pollWorkerState(false); }, 3000);
  document.addEventListener("visibilitychange", () => { if (document.visibilityState === "visible") pollWorkerState(false); });

  requestAnimationFrame(tick);
})();
