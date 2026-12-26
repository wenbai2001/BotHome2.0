/**
 * BotHome2.0 Free Cloudflare Worker (v2.0.0)
 * - Serves Unity 6 WebGL PWA Static Assets + Real-Time Two-Phone Sync on home.littlechickenwhite.dpdns.org
 * - Daily UTC+8 Poke & Paper Plane Counters (synced between both phones, resets daily)
 * - Built-in Dual Cron Triggers (zero UI button needed for weather):
 *   1. 14 5 * * * (13:14:00 UTC+8): Daily 13:14 Heartbeat iOS Lock-Screen Push
 *   2. 0 15 * * * (23:00:00 UTC+8): Nightly Tomorrow Weather & Care Reminder for each phone's own city!
 * - Pure Web Crypto RFC 8292 (VAPID ES256) + RFC 8291 (aes128gcm) — zero npm dependencies.
 */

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

function corsHeaders(request) {
  const origin = request?.headers?.get("Origin") || "*";
  return {
    "Access-Control-Allow-Origin": origin,
    "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
    "Access-Control-Allow-Headers": "Content-Type",
    "Access-Control-Max-Age": "86400",
    "Cache-Control": "no-store",
  };
}

function jsonResp(data, status = 200, request = null) {
  return new Response(JSON.stringify(data), {
    status,
    headers: { "Content-Type": "application/json; charset=utf-8", ...corsHeaders(request) },
  });
}

function getUtc8DateParts(now = new Date()) {
  const utc8 = new Date(now.getTime() + 8 * 3600 * 1000);
  const y = utc8.getUTCFullYear();
  const m = String(utc8.getUTCMonth() + 1).padStart(2, "0");
  const d = String(utc8.getUTCDate()).padStart(2, "0");
  const hh = String(utc8.getUTCHours()).padStart(2, "0");
  const mm = String(utc8.getUTCMinutes()).padStart(2, "0");
  const dayNum = Math.floor(Date.UTC(y, utc8.getUTCMonth(), utc8.getUTCDate()) / 86400000);
  return { dateStr: `${y}-${m}-${d}`, timeStr: `${hh}:${mm}`, dayNum };
}

function daysBetween(dateA, dateB) {
  if (!dateA || !dateB) return null;
  const pa = dateA.split("-").map(Number);
  const pb = dateB.split("-").map(Number);
  if (pa.length !== 3 || pb.length !== 3) return null;
  const ta = Date.UTC(pa[0], pa[1] - 1, pa[2]);
  const tb = Date.UTC(pb[0], pb[1] - 1, pb[2]);
  if (Number.isNaN(ta) || Number.isNaN(tb)) return null;
  return Math.round((tb - ta) / 86400000);
}

function sanitizeRoomId(raw) {
  const clean = String(raw || "default").trim().replace(/[^a-zA-Z0-9_-]/g, "").slice(0, 48);
  return clean || "default";
}

const MOOD_META = {
  ecstatic: { emoji: "🤩", label: "相当开心", care: "分享一份今日份的超级好心情给你 ✨" },
  happy:    { emoji: "😊", label: "愉悦",     care: "今天心情不错，快点开小窝一起开心~" },
  gloomy:   { emoji: "😒", label: "郁闷",     care: "有点小郁闷，快去发架纸飞机哄哄 TA ✈️" },
  painful:  { emoji: "😖", label: "非常痛苦", care: "TA 今天很难受，快去戳一戳抱抱 TA 💕" },
  sad:      { emoji: "😢", label: "伤心",     care: "TA 有点难过，快给 TA 贴一张暖心便利贴吧 💌" },
  tired:    { emoji: "🥱", label: "劳累",     care: "辛苦一天啦，提醒 TA 早点休息别太累 🌙" },
};

function defaultDailyStats(dateStr) {
  return { date: dateStr, planeCount: 0, pokeCount: 0, hzPlanes: 0, sgPlanes: 0, hzPokes: 0, sgPokes: 0 };
}

function defaultRoomState(today) {
  const qIdx = Math.abs(today.dayNum) % DAILY_QUESTIONS.length;
  return {
    hz: { scene: 0, state: 0, updatedAt: 0 },
    sg: { scene: 0, state: 0, updatedAt: 0 },
    lastPlane: { id: 0, from: "", ts: 0 },
    lastPoke: { id: 0, from: "", ts: 0 },
    note: { text: "想你啦!", from: "", ts: 0 },
    anniversary: { startDate: "", nextMeetDate: "", custom1314Msg: "" },
    dailyStats: defaultDailyStats(today.dateStr),
    dailyQuestion: { date: today.dateStr, questionIndex: qIdx, hzAnswer: "", sgAnswer: "", history: [] },
    moodCalendar: {},
    subscriptions: { hz: null, sg: null },
  };
}

function ensureDailyRecordsCurrent(room, today) {
  const qIdx = Math.abs(today.dayNum) % DAILY_QUESTIONS.length;
  if (!room.dailyQuestion) {
    room.dailyQuestion = { date: today.dateStr, questionIndex: qIdx, hzAnswer: "", sgAnswer: "", history: [] };
  } else if (room.dailyQuestion.date !== today.dateStr) {
    if (room.dailyQuestion.hzAnswer || room.dailyQuestion.sgAnswer) {
      const hist = Array.isArray(room.dailyQuestion.history) ? room.dailyQuestion.history : [];
      hist.unshift({
        date: room.dailyQuestion.date,
        questionIndex: room.dailyQuestion.questionIndex,
        hzAnswer: room.dailyQuestion.hzAnswer,
        sgAnswer: room.dailyQuestion.sgAnswer,
      });
      room.dailyQuestion.history = hist.slice(0, 7);
    }
    room.dailyQuestion.date = today.dateStr;
    room.dailyQuestion.questionIndex = qIdx;
    room.dailyQuestion.hzAnswer = "";
    room.dailyQuestion.sgAnswer = "";
  }

  if (!room.dailyStats || room.dailyStats.date !== today.dateStr) {
    room.dailyStats = defaultDailyStats(today.dateStr);
  }
  if (!room.moodCalendar || typeof room.moodCalendar !== "object") {
    room.moodCalendar = {};
  }
}

function stripPrivateForClient(room) {
  return {
    hz: room.hz,
    sg: room.sg,
    lastPlane: room.lastPlane,
    lastPoke: room.lastPoke,
    note: room.note,
    anniversary: room.anniversary,
    dailyStats: room.dailyStats,
    dailyQuestion: room.dailyQuestion,
    moodCalendar: room.moodCalendar || {},
    pushStatus: {
      hz: Boolean(room.subscriptions?.hz?.endpoint),
      sg: Boolean(room.subscriptions?.sg?.endpoint),
    },
    serverUtc8: getUtc8DateParts().timeStr,
  };
}

// ===== PURE WEB CRYPTO RFC 8292 (VAPID) + RFC 8291 (aes128gcm) WEB PUSH =====
function b64UrlEncode(bytes) {
  const arr = bytes instanceof Uint8Array ? bytes : new Uint8Array(bytes);
  let bin = "";
  for (let i = 0; i < arr.length; i++) bin += String.fromCharCode(arr[i]);
  return btoa(bin).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}

function b64UrlDecode(str) {
  const pad = "=".repeat((4 - (str.length % 4)) % 4);
  const b64 = (str + pad).replace(/-/g, "+").replace(/_/g, "/");
  const bin = atob(b64);
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out;
}

function concatBytes(...chunks) {
  let len = 0;
  for (const c of chunks) len += c.length;
  const out = new Uint8Array(len);
  let off = 0;
  for (const c of chunks) {
    out.set(c, off);
    off += c.length;
  }
  return out;
}

async function hmacSha256(keyBytes, dataBytes) {
  const key = await crypto.subtle.importKey("raw", keyBytes, { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  return new Uint8Array(await crypto.subtle.sign("HMAC", key, dataBytes));
}

async function hkdfSingleBlock(salt, ikm, info, outLen) {
  const prk = await hmacSha256(salt, ikm);
  const t1 = await hmacSha256(prk, concatBytes(info, new Uint8Array([1])));
  return t1.slice(0, outLen);
}

async function createVapidAuthHeader(endpoint, publicKeyB64u, privateKeyB64u, subject) {
  const origin = new URL(endpoint).origin;
  const pubRaw = b64UrlDecode(publicKeyB64u);
  if (pubRaw.length !== 65 || pubRaw[0] !== 4) {
    throw new Error("VAPID_PUBLIC_KEY must be 65-byte uncompressed P-256 base64url");
  }
  const jwk = {
    kty: "EC",
    crv: "P-256",
    x: b64UrlEncode(pubRaw.slice(1, 33)),
    y: b64UrlEncode(pubRaw.slice(33, 65)),
    d: privateKeyB64u,
  };
  const privKey = await crypto.subtle.importKey("jwk", jwk, { name: "ECDSA", namedCurve: "P-256" }, false, ["sign"]);
  const te = new TextEncoder();
  const headerB64 = b64UrlEncode(te.encode(JSON.stringify({ typ: "JWT", alg: "ES256" })));
  const exp = Math.floor(Date.now() / 1000) + 12 * 3600;
  const payloadB64 = b64UrlEncode(te.encode(JSON.stringify({ aud: origin, exp, sub: subject || "mailto:dualcity@example.com" })));
  const signingInput = te.encode(`${headerB64}.${payloadB64}`);
  const sigRaw = new Uint8Array(await crypto.subtle.sign({ name: "ECDSA", hash: "SHA-256" }, privKey, signingInput));
  const jwt = `${headerB64}.${payloadB64}.${b64UrlEncode(sigRaw)}`;
  return `vapid t=${jwt}, k=${publicKeyB64u}`;
}

async function encryptWebPushPayload(subscription, payloadObj) {
  const te = new TextEncoder();
  const uaPublic = b64UrlDecode(subscription.keys.p256dh);
  const authSecret = b64UrlDecode(subscription.keys.auth);

  const ephemeral = await crypto.subtle.generateKey({ name: "ECDH", namedCurve: "P-256" }, true, ["deriveBits"]);
  const asPublic = new Uint8Array(await crypto.subtle.exportKey("raw", ephemeral.publicKey));
  const uaKey = await crypto.subtle.importKey("raw", uaPublic, { name: "ECDH", namedCurve: "P-256" }, false, []);
  const ecdhSecret = new Uint8Array(await crypto.subtle.deriveBits({ name: "ECDH", public: uaKey }, ephemeral.privateKey, 256));

  const keyInfo = concatBytes(te.encode("WebPush: info\0"), uaPublic, asPublic);
  const ikm = await hkdfSingleBlock(authSecret, ecdhSecret, keyInfo, 32);

  const salt = crypto.getRandomValues(new Uint8Array(16));
  const prk = await hmacSha256(salt, ikm);
  const cek = (await hmacSha256(prk, concatBytes(te.encode("Content-Encoding: aes128gcm\0"), new Uint8Array([1])))).slice(0, 16);
  const nonce = (await hmacSha256(prk, concatBytes(te.encode("Content-Encoding: nonce\0"), new Uint8Array([1])))).slice(0, 12);

  const plain = concatBytes(te.encode(JSON.stringify(payloadObj)), new Uint8Array([2]));
  const aesKey = await crypto.subtle.importKey("raw", cek, { name: "AES-GCM" }, false, ["encrypt"]);
  const cipher = new Uint8Array(await crypto.subtle.encrypt({ name: "AES-GCM", iv: nonce }, aesKey, plain));

  const rsBytes = new Uint8Array(4);
  new DataView(rsBytes.buffer).setUint32(0, 4096, false);
  return concatBytes(salt, rsBytes, new Uint8Array([asPublic.length]), asPublic, cipher);
}

async function sendWebPush(env, subscription, payloadObj) {
  if (!subscription?.endpoint || !subscription?.keys?.p256dh || !subscription?.keys?.auth) {
    return { ok: false, skipped: true };
  }
  if (!env.VAPID_PUBLIC_KEY || !env.VAPID_PRIVATE_KEY) {
    return { ok: false, error: "VAPID keys not configured in Worker secrets" };
  }
  const authHeader = await createVapidAuthHeader(
    subscription.endpoint,
    env.VAPID_PUBLIC_KEY,
    env.VAPID_PRIVATE_KEY,
    env.VAPID_SUBJECT
  );
  const body = await encryptWebPushPayload(subscription, payloadObj);
  const res = await fetch(subscription.endpoint, {
    method: "POST",
    headers: {
      Authorization: authHeader,
      TTL: "86400",
      Urgency: "high",
      "Content-Encoding": "aes128gcm",
      "Content-Type": "application/octet-stream",
    },
    body,
  });
  return { ok: res.ok, status: res.status, expired: res.status === 404 || res.status === 410 };
}

function build1314Payload(room, today) {
  const ann = room.anniversary || {};
  const together = daysBetween(ann.startDate, today.dateStr);
  const meetLeft = daysBetween(today.dateStr, ann.nextMeetDate);
  const qIdx = Math.abs(today.dayNum) % DAILY_QUESTIONS.length;
  const quote = (ann.custom1314Msg && ann.custom1314Msg.trim())
    ? ann.custom1314Msg.trim()
    : ROMANTIC_1314_QUOTES[Math.abs(today.dayNum) % ROMANTIC_1314_QUOTES.length];

  const metaParts = [];
  if (together !== null && together >= 0) metaParts.push(`在一起第 ${together + 1} 天`);
  if (meetLeft !== null && meetLeft >= 0) metaParts.push(meetLeft === 0 ? "就是今天见面!" : `距见面 ${meetLeft} 天`);
  const title = metaParts.length
    ? `💕 13:14 心动时刻 · ${metaParts.join(" · ")}`
    : "💕 13:14 杭州 ↔ 新加坡心动时刻";
  const qSnippet = DAILY_QUESTIONS[qIdx].slice(0, 22);
  const body = `${quote}\n今日一问：${qSnippet}…`;
  return { title, body, tag: `bothome-1314-${today.dateStr}`, url: "./?trigger=1314" };
}

// ===== BUILT-IN 23:00 TOMORROW WEATHER FORECAST PUSH (Open-Meteo, per protagonist's city) =====
function describeWmoCode(code) {
  if (code === 0) return { icon: "☀️", text: "晴朗", rain: false, storm: false, snow: false };
  if (code <= 2) return { icon: "🌤️", text: "多云转晴", rain: false, storm: false, snow: false };
  if (code === 3) return { icon: "☁️", text: "阴天", rain: false, storm: false, snow: false };
  if (code === 45 || code === 48) return { icon: "🌫️", text: "有雾", rain: false, storm: false, snow: false };
  if (code >= 51 && code <= 57) return { icon: "🌦️", text: "有小雨", rain: true, storm: false, snow: false };
  if (code >= 61 && code <= 65) return { icon: "🌧️", text: code >= 65 ? "有大雨" : "有雨", rain: true, storm: false, snow: false };
  if (code >= 66 && code <= 67) return { icon: "🌧️", text: "有冻雨", rain: true, storm: false, snow: false };
  if (code >= 71 && code <= 77) return { icon: "❄️", text: "有降雪", rain: false, storm: false, snow: true };
  if (code >= 80 && code <= 82) return { icon: "🌦️", text: "有阵雨", rain: true, storm: false, snow: false };
  if (code >= 85 && code <= 86) return { icon: "❄️", text: "有阵雪", rain: false, storm: false, snow: true };
  if (code >= 95) return { icon: "⛈️", text: "有雷阵雨", rain: true, storm: true, snow: false };
  return { icon: "🌤️", text: "多云", rain: false, storm: false, snow: false };
}

async function fetchTomorrowWeatherPayload(role, today) {
  const isHz = role === "hz";
  const cityName = isHz ? "杭州" : "新加坡";
  const lat = isHz ? "30.2741" : "1.3521";
  const lon = isHz ? "120.1551" : "103.8198";
  const tz = isHz ? "Asia%2FShanghai" : "Asia%2FSingapore";
  const apiUrl = `https://api.open-meteo.com/v1/forecast?latitude=${lat}&longitude=${lon}&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=${tz}&forecast_days=2`;

  try {
    const res = await fetch(apiUrl);
    if (!res.ok) throw new Error("HTTP " + res.status);
    const data = await res.json();
    const d = data.daily || {};
    const idx = (d.weather_code && d.weather_code.length > 1) ? 1 : 0;
    const code = Number(d.weather_code?.[idx] ?? 2);
    const tmax = Math.round(Number(d.temperature_2m_max?.[idx] ?? 24));
    const tmin = Math.round(Number(d.temperature_2m_min?.[idx] ?? 16));
    const pop = Math.round(Number(d.precipitation_probability_max?.[idx] ?? 0));
    const info = describeWmoCode(code);

    const tips = [];
    if (info.storm) {
      tips.push("出门务必带伞，雷雨时段尽量少在户外逗留");
    } else if (info.rain || pop >= 50) {
      tips.push(`降水概率 ${pop}%，出门记得带伞、注意防滑`);
    } else if (info.snow) {
      tips.push("路面容易结冰打滑，出门穿暖和点注意脚下");
    }

    if (tmin <= 8) {
      tips.push("天气偏冷，多穿件厚外套别着凉");
    } else if (tmax >= 32) {
      tips.push("白天比较热、紫外线强，记得防晒和多喝水");
    } else if (tmax - tmin >= 10) {
      tips.push("早晚温差较大，建议带件薄外套方便穿脱");
    }

    if (tips.length === 0) {
      tips.push("温度很舒服，祝你明天心情也一样好");
    }

    const title = `${info.icon} 晚安 · ${cityName}明天${info.text}（${tmin}°~${tmax}°）`;
    const body = `${tips.join("；")}。23:00 啦，早点休息晚安好梦 🌙`;
    return { title, body, tag: `bothome-weather-${role}-${today.dateStr}`, url: "./" };
  } catch (_) {
    return {
      title: `🌙 晚安 · ${cityName}明日天气贴心提醒`,
      body: "23:00 啦，记得看看明天天气增减衣物，早点休息晚安好梦~",
      tag: `bothome-weather-${role}-${today.dateStr}`,
      url: "./",
    };
  }
}

async function loadRoom(env, roomId, today) {
  const raw = await env.DUALCITY_KV.get(`room:${roomId}`);
  const room = raw ? JSON.parse(raw) : defaultRoomState(today);
  ensureDailyRecordsCurrent(room, today);
  return room;
}

async function registerRoomInIndex(env, roomId) {
  const raw = await env.DUALCITY_KV.get("rooms:index");
  const list = raw ? JSON.parse(raw) : [];
  if (!list.includes(roomId)) {
    list.push(roomId);
    await env.DUALCITY_KV.put("rooms:index", JSON.stringify(list.slice(-100)));
  }
}

export default {
  async fetch(request, env, ctx) {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: corsHeaders(request) });
    }
    const url = new URL(request.url);
    const today = getUtc8DateParts();

    // Serve Unity 6 pre-compressed .br / .gz WebGL bundles with exact single Content-Encoding
    // using Cloudflare Workers' encodeBody: "manual" so the edge NEVER double-compresses them!
    if (url.pathname.startsWith("/Build/") && (url.pathname.endsWith(".br") || url.pathname.endsWith(".gz")) && env.ASSETS) {
      const isBr = url.pathname.endsWith(".br");
      const assetReq = new Request(request.url, { method: "GET" });
      const assetRes = await env.ASSETS.fetch(assetReq);
      if (!assetRes.ok) return assetRes;
      let contentType = "application/octet-stream";
      if (url.pathname.includes(".wasm.")) contentType = "application/wasm";
      else if (url.pathname.includes(".js.")) contentType = "application/javascript";
      const headers = new Headers();
      headers.set("Content-Type", contentType);
      headers.set("Content-Encoding", isBr ? "br" : "gzip");
      headers.set("Cache-Control", "public, max-age=31536000, immutable");
      headers.set("Vary", "Accept-Encoding");
      const contentLen = assetRes.headers.get("Content-Length");
      if (contentLen) headers.set("Content-Length", contentLen);
      const etag = assetRes.headers.get("ETag");
      if (etag) headers.set("ETag", etag);
      return new Response(request.method === "HEAD" ? null : assetRes.body, {
        status: 200,
        headers,
        encodeBody: "manual",
      });
    }

    if (url.pathname === "/health" || (url.pathname === "/" && !env.ASSETS)) {
      return jsonResp({
        ok: true,
        service: "BotHome2.0 Sync, 13:14 & 23:00 Weather Push",
        utc8Date: today.dateStr,
        utc8Time: today.timeStr,
        vapidConfigured: Boolean(env.VAPID_PUBLIC_KEY && env.VAPID_PRIVATE_KEY),
      }, 200, request);
    }

    if (url.pathname === "/api/vapid-public-key") {
      return jsonResp({ publicKey: env.VAPID_PUBLIC_KEY || "" }, 200, request);
    }

    if (url.pathname === "/api/weather-preview" && request.method === "GET") {
      const role = url.searchParams.get("role") === "sg" ? "sg" : "hz";
      const payload = await fetchTomorrowWeatherPayload(role, today);
      return jsonResp(payload, 200, request);
    }

    if (!env.DUALCITY_KV) {
      if (env.ASSETS) return env.ASSETS.fetch(request);
      return jsonResp({ ok: false, error: "DUALCITY_KV namespace is not bound" }, 500, request);
    }

    const roomId = sanitizeRoomId(url.searchParams.get("room"));

    if (url.pathname === "/api/state" && request.method === "GET") {
      const room = await loadRoom(env, roomId, today);
      return jsonResp(stripPrivateForClient(room), 200, request);
    }

    if (url.pathname === "/api/push/subscribe" && request.method === "POST") {
      const body = await request.json().catch(() => ({}));
      const role = body.role === "sg" ? "sg" : "hz";
      if (!body.subscription?.endpoint) {
        return jsonResp({ ok: false, error: "Missing push subscription" }, 400, request);
      }
      const room = await loadRoom(env, roomId, today);
      room.subscriptions = room.subscriptions || { hz: null, sg: null };
      room.subscriptions[role] = body.subscription;
      await env.DUALCITY_KV.put(`room:${roomId}`, JSON.stringify(room));
      await registerRoomInIndex(env, roomId);
      return jsonResp({ ok: true, role, pushStatus: stripPrivateForClient(room).pushStatus }, 200, request);
    }

    if (url.pathname === "/api/push/test1314" && request.method === "POST") {
      const body = await request.json().catch(() => ({}));
      const room = await loadRoom(env, roomId, today);
      const payload = build1314Payload(room, today);
      payload.tag = `bothome-test-${Date.now()}`;
      const targetRoles = body.role === "hz" || body.role === "sg" ? [body.role] : ["hz", "sg"];
      const results = {};
      for (const r of targetRoles) {
        results[r] = await sendWebPush(env, room.subscriptions?.[r], payload);
      }
      return jsonResp({ ok: true, results }, 200, request);
    }

    if (url.pathname === "/api/push/test-weather" && request.method === "POST") {
      const body = await request.json().catch(() => ({}));
      const role = body.role === "sg" ? "sg" : "hz";
      const room = await loadRoom(env, roomId, today);
      const payload = await fetchTomorrowWeatherPayload(role, today);
      payload.tag = `bothome-weather-test-${Date.now()}`;
      const res = await sendWebPush(env, room.subscriptions?.[role], payload);
      return jsonResp({ ok: true, payload, result: res }, 200, request);
    }

    if (url.pathname === "/api/sync" && request.method === "POST") {
      const patch = await request.json().catch(() => ({}));
      const role = patch.role === "sg" ? "sg" : "hz";
      const partnerRole = role === "hz" ? "sg" : "hz";
      const fromName = role === "hz" ? "杭州" : "新加坡";
      const nowMs = Date.now();

      const room = await loadRoom(env, roomId, today);
      const pushQueue = [];

      if (patch.myState && typeof patch.myState === "object") {
        const cur = room[role] || { scene: 0, state: 0, updatedAt: 0 };
        if (typeof patch.myState.scene === "number") cur.scene = patch.myState.scene;
        if (typeof patch.myState.state === "number") cur.state = patch.myState.state;
        cur.updatedAt = nowMs;
        room[role] = cur;
      }

      if (patch.plane) {
        room.lastPlane = { id: nowMs, from: role, ts: nowMs };
        room.dailyStats.planeCount = (room.dailyStats.planeCount || 0) + 1;
        if (role === "hz") room.dailyStats.hzPlanes = (room.dailyStats.hzPlanes || 0) + 1;
        else room.dailyStats.sgPlanes = (room.dailyStats.sgPlanes || 0) + 1;
        pushQueue.push({
          title: `✈️ ${fromName}向你放飞了第 ${room.dailyStats.planeCount} 架纸飞机！`,
          body: "跨过 3,580 km 的思念正在飞来，快打开 BotHome2.0 接住~",
          tag: "bothome-plane",
          url: "./",
        });
      }

      if (patch.poke) {
        room.lastPoke = { id: nowMs, from: role, ts: nowMs };
        room.dailyStats.pokeCount = (room.dailyStats.pokeCount || 0) + 1;
        if (role === "hz") room.dailyStats.hzPokes = (room.dailyStats.hzPokes || 0) + 1;
        else room.dailyStats.sgPokes = (room.dailyStats.sgPokes || 0) + 1;
        pushQueue.push({
          title: `💕 ${fromName}的 TA 戳了戳你（今日第 ${room.dailyStats.pokeCount} 次）`,
          body: "隔着屏幕拍了拍你的肩膀，快去回戳一下吧~",
          tag: "bothome-poke",
          url: "./",
        });
      }

      if (typeof patch.note === "string" && patch.note.trim()) {
        const cleanNote = patch.note.trim().slice(0, 80);
        room.note = { text: cleanNote, from: role, ts: nowMs };
        pushQueue.push({
          title: `📝 ${fromName}给你贴了新便利贴`,
          body: cleanNote,
          tag: "bothome-note",
          url: "./",
        });
      }

      if (patch.anniversary && typeof patch.anniversary === "object") {
        room.anniversary = {
          startDate: String(patch.anniversary.startDate || "").slice(0, 10),
          nextMeetDate: String(patch.anniversary.nextMeetDate || "").slice(0, 10),
          custom1314Msg: String(patch.anniversary.custom1314Msg || "").slice(0, 80),
        };
      }

      if (typeof patch.dailyAnswer === "string" && patch.dailyAnswer.trim()) {
        const ans = patch.dailyAnswer.trim().slice(0, 200);
        if (role === "hz") room.dailyQuestion.hzAnswer = ans;
        else room.dailyQuestion.sgAnswer = ans;
        const bothDone = Boolean(room.dailyQuestion.hzAnswer && room.dailyQuestion.sgAnswer);
        pushQueue.push({
          title: bothDone ? "🔓 今日一问双人答案已解锁！" : `💌 ${fromName}已回答今日一问`,
          body: bothDone ? "两人都写完啦，快打开小窝看看 TA 写了什么~" : "快写下你的回答，一起解锁今天的双向盲盒！",
          tag: "bothome-daily",
          url: "./?open=daily",
        });
      }

      if (patch.mood && typeof patch.mood === "object") {
        const mDate = String(patch.mood.date || today.dateStr).slice(0, 10);
        const mKey = String(patch.mood.mood || "").trim();
        if (/^\d{4}-\d{2}-\d{2}$/.test(mDate) && (mKey === "" || MOOD_META[mKey])) {
          room.moodCalendar = room.moodCalendar || {};
          const entry = Object.assign({ hz: "", sg: "" }, room.moodCalendar[mDate] || {});
          entry[role] = mKey;
          if (!entry.hz && !entry.sg) delete room.moodCalendar[mDate];
          else room.moodCalendar[mDate] = entry;
          // Prune beyond 400 days to keep KV compact
          const keys = Object.keys(room.moodCalendar).sort();
          if (keys.length > 400) {
            for (const oldK of keys.slice(0, keys.length - 400)) delete room.moodCalendar[oldK];
          }
          if (mKey && MOOD_META[mKey]) {
            const meta = MOOD_META[mKey];
            pushQueue.push({
              title: `${meta.emoji} ${fromName}记录了今日心情：${meta.label}`,
              body: meta.care,
              tag: `bothome-mood-${role}-${mDate}`,
              url: "./?open=calendar",
            });
          }
        }
      }

      await env.DUALCITY_KV.put(`room:${roomId}`, JSON.stringify(room));
      await registerRoomInIndex(env, roomId);

      const partnerSub = room.subscriptions?.[partnerRole];
      if (partnerSub && pushQueue.length > 0) {
        ctx.waitUntil((async () => {
          for (const msg of pushQueue) {
            const r = await sendWebPush(env, partnerSub, msg).catch(() => ({ ok: false }));
            if (r.expired) {
              room.subscriptions[partnerRole] = null;
              await env.DUALCITY_KV.put(`room:${roomId}`, JSON.stringify(room));
              break;
            }
          }
        })());
      }

      return jsonResp(stripPrivateForClient(room), 200, request);
    }

    if (env.ASSETS) {
      return env.ASSETS.fetch(request);
    }
    return jsonResp({ ok: false, error: "Not found" }, 404, request);
  },

  // Dual scheduled triggers:
  // 1) "14 5 * * *" = 13:14:00 UTC+8 -> Daily 13:14 Heartbeat Reminder
  // 2) "0 15 * * *" = 23:00:00 UTC+8 -> Nightly Tomorrow Weather & Care Reminder for each phone's own city!
  async scheduled(event, env, ctx) {
    if (!env.DUALCITY_KV || !env.VAPID_PUBLIC_KEY || !env.VAPID_PRIVATE_KEY) return;
    const today = getUtc8DateParts();
    const rawIdx = await env.DUALCITY_KV.get("rooms:index");
    const roomIds = rawIdx ? JSON.parse(rawIdx) : [];
    const isNightWeather = event.cron === "0 15 * * *" || new Date().getUTCHours() === 15;

    ctx.waitUntil((async () => {
      // Pre-fetch tomorrow's weather once for HZ & SG if 23:00 trigger
      let weatherPayloads = null;
      if (isNightWeather) {
        const [hzW, sgW] = await Promise.all([
          fetchTomorrowWeatherPayload("hz", today),
          fetchTomorrowWeatherPayload("sg", today),
        ]);
        weatherPayloads = { hz: hzW, sg: sgW };
      }

      for (const roomId of roomIds) {
        const room = await loadRoom(env, roomId, today);
        const p1314 = isNightWeather ? null : build1314Payload(room, today);
        let dirty = false;
        for (const r of ["hz", "sg"]) {
          const sub = room.subscriptions?.[r];
          if (!sub) continue;
          const payload = isNightWeather ? weatherPayloads[r] : p1314;
          const res = await sendWebPush(env, sub, payload).catch(() => ({ ok: false }));
          if (res.expired) {
            room.subscriptions[r] = null;
            dirty = true;
          }
        }
        if (dirty) {
          await env.DUALCITY_KV.put(`room:${roomId}`, JSON.stringify(room));
        }
      }
    })());
  },
};
