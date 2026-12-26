/**
 * BotHome2.0 Free Cloudflare Worker (v1.0.0)
 * - Real-time Two-Phone Sync (Hangzhou <-> Singapore: scenes, poses, lamps, paper planes, pokes, notes, alarms, daily question)
 * - Exact 13:14:00 UTC+8 Daily iOS Lock-Screen Web Push (RFC 8292 VAPID ES256 + RFC 8291 aes128gcm, 100% pure Web Crypto API!)
 * - Zero npm dependencies — runs natively on Cloudflare Workers Free Tier ($0/month).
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

function defaultRoomState(today) {
  const qIdx = Math.abs(today.dayNum) % DAILY_QUESTIONS.length;
  return {
    hz: { scene: 0, state: 0, lampOn: true, updatedAt: 0 },
    sg: { scene: 0, state: 0, lampOn: true, updatedAt: 0 },
    lastPlane: { id: 0, from: "", ts: 0 },
    lastPoke: { id: 0, from: "", ts: 0 },
    note: { text: "想你啦!", from: "", ts: 0 },
    anniversary: { startDate: "", nextMeetDate: "", custom1314Msg: "" },
    pendingAlarm: { id: 0, from: "", to: "", time: "08:00", label: "早安叫早", accepted: true, ts: 0 },
    dailyQuestion: { date: today.dateStr, questionIndex: qIdx, hzAnswer: "", sgAnswer: "", history: [] },
    subscriptions: { hz: null, sg: null },
  };
}

function ensureDailyQuestionCurrent(room, today) {
  const qIdx = Math.abs(today.dayNum) % DAILY_QUESTIONS.length;
  if (!room.dailyQuestion) {
    room.dailyQuestion = { date: today.dateStr, questionIndex: qIdx, hzAnswer: "", sgAnswer: "", history: [] };
    return;
  }
  if (room.dailyQuestion.date !== today.dateStr) {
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
}

function stripPrivateForClient(room) {
  return {
    hz: room.hz,
    sg: room.sg,
    lastPlane: room.lastPlane,
    lastPoke: room.lastPoke,
    note: room.note,
    anniversary: room.anniversary,
    pendingAlarm: room.pendingAlarm,
    dailyQuestion: room.dailyQuestion,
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

  const plain = concatBytes(te.encode(JSON.stringify(payloadObj)), new Uint8Array([2])); // RFC 8188 final record delimiter 0x02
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
  return { title, body, tag: `dualcity-1314-${today.dateStr}`, url: "./?trigger=1314" };
}

async function loadRoom(env, roomId, today) {
  const raw = await env.DUALCITY_KV.get(`room:${roomId}`);
  const room = raw ? JSON.parse(raw) : defaultRoomState(today);
  ensureDailyQuestionCurrent(room, today);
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

    if (url.pathname === "/health" || (url.pathname === "/" && !env.ASSETS)) {
      return jsonResp({
        ok: true,
        service: "BotHome2.0 Sync & 13:14 Web Push",
        utc8Date: today.dateStr,
        utc8Time: today.timeStr,
        vapidConfigured: Boolean(env.VAPID_PUBLIC_KEY && env.VAPID_PRIVATE_KEY),
      }, 200, request);
    }

    if (url.pathname === "/api/vapid-public-key") {
      return jsonResp({ publicKey: env.VAPID_PUBLIC_KEY || "" }, 200, request);
    }

    if (!env.DUALCITY_KV) {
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
      payload.tag = `dualcity-test-${Date.now()}`;
      const targetRoles = body.role === "hz" || body.role === "sg" ? [body.role] : ["hz", "sg"];
      const results = {};
      for (const r of targetRoles) {
        results[r] = await sendWebPush(env, room.subscriptions?.[r], payload);
      }
      return jsonResp({ ok: true, results }, 200, request);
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
        const cur = room[role] || { scene: 0, state: 0, lampOn: true, updatedAt: 0 };
        if (typeof patch.myState.scene === "number") cur.scene = patch.myState.scene;
        if (typeof patch.myState.state === "number") cur.state = patch.myState.state;
        if (typeof patch.myState.lampOn === "boolean") cur.lampOn = patch.myState.lampOn;
        cur.updatedAt = nowMs;
        room[role] = cur;
      }

      if (patch.plane) {
        room.lastPlane = { id: nowMs, from: role, ts: nowMs };
        pushQueue.push({
          title: `✈️ ${fromName}向你放飞了纸飞机！`,
          body: "跨过 3,580 km 的思念正在飞来，快打开双城小窝接住~",
          tag: "dualcity-plane",
          url: "./",
        });
      }

      if (patch.poke) {
        room.lastPoke = { id: nowMs, from: role, ts: nowMs };
        pushQueue.push({
          title: `💕 ${fromName}的 TA 戳了戳你`,
          body: "隔着屏幕拍了拍你的肩膀，快去回戳一下吧~",
          tag: "dualcity-poke",
          url: "./",
        });
      }

      if (typeof patch.note === "string" && patch.note.trim()) {
        const cleanNote = patch.note.trim().slice(0, 80);
        room.note = { text: cleanNote, from: role, ts: nowMs };
        pushQueue.push({
          title: `📝 ${fromName}给你贴了新便利贴`,
          body: cleanNote,
          tag: "dualcity-note",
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

      if (patch.alarm && typeof patch.alarm === "object" && patch.alarm.time) {
        const timeStr = String(patch.alarm.time).slice(0, 5);
        const label = String(patch.alarm.label || "早安叫早").slice(0, 30);
        const toRole = patch.alarm.to === "hz" || patch.alarm.to === "sg" ? patch.alarm.to : partnerRole;
        room.pendingAlarm = { id: nowMs, from: role, to: toRole, time: timeStr, label, accepted: false, ts: nowMs };
        if (toRole === partnerRole) {
          pushQueue.push({
            title: `⏰ ${fromName}给你设了 ${timeStr} 叫早闹钟`,
            body: `「${label}」— 点开小窝一键写入 iPhone 系统时钟！`,
            tag: "dualcity-alarm",
            url: "./?open=alarm",
          });
        }
      }

      if (patch.alarmAccept && room.pendingAlarm) {
        room.pendingAlarm.accepted = true;
      }

      if (typeof patch.dailyAnswer === "string" && patch.dailyAnswer.trim()) {
        const ans = patch.dailyAnswer.trim().slice(0, 200);
        if (role === "hz") room.dailyQuestion.hzAnswer = ans;
        else room.dailyQuestion.sgAnswer = ans;
        const bothDone = Boolean(room.dailyQuestion.hzAnswer && room.dailyQuestion.sgAnswer);
        pushQueue.push({
          title: bothDone ? "🔓 今日一问双人答案已解锁！" : `💌 ${fromName}已回答今日一问`,
          body: bothDone ? "两人都写完啦，快打开小窝看看 TA 写了什么~" : "快写下你的回答，一起解锁今天的双向盲盒！",
          tag: "dualcity-daily",
          url: "./?open=daily",
        });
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

  // Runs every day at 05:14 UTC = 13:14:00 UTC+8 sharp!
  async scheduled(event, env, ctx) {
    if (!env.DUALCITY_KV || !env.VAPID_PUBLIC_KEY || !env.VAPID_PRIVATE_KEY) return;
    const today = getUtc8DateParts();
    const rawIdx = await env.DUALCITY_KV.get("rooms:index");
    const roomIds = rawIdx ? JSON.parse(rawIdx) : [];

    ctx.waitUntil((async () => {
      for (const roomId of roomIds) {
        const room = await loadRoom(env, roomId, today);
        const payload = build1314Payload(room, today);
        let dirty = false;
        for (const r of ["hz", "sg"]) {
          const sub = room.subscriptions?.[r];
          if (!sub) continue;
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
