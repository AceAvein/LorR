/**
 * LorR schedule email Worker (SendGrid).
 * Free alternative to Firebase Cloud Functions / Blaze.
 *
 * POST /v1/welcome  — Unity on create (saves subscriber + sends welcome)
 * POST /v1/sync     — Unity on open/select (refresh today's schedule cache)
 * Cron 00:00 UTC    — 08:00 Asia/Manila daily schedule emails
 */

const MODULE_FALLBACK = [
  "Reaction Light · —",
  "Ball Drop · —",
  "Object Placement · —",
  "Pen Trace · —",
];

export default {
  async fetch(request, env, ctx) {
    try {
      return await handleRequest(request, env);
    } catch (err) {
      console.error(err);
      return json({ ok: false, error: String(err && err.message ? err.message : err) }, 500);
    }
  },

  async scheduled(event, env, ctx) {
    ctx.waitUntil(runDaily(env));
  },
};

async function handleRequest(request, env) {
  const url = new URL(request.url);

  if (request.method === "GET" && (url.pathname === "/" || url.pathname === "/health")) {
    return json({
      ok: true,
      service: "lorr-schedule-email",
      from: env.FROM_EMAIL || "lorr@tipclinic.com",
    });
  }

  if (request.method === "OPTIONS") {
    return new Response(null, { status: 204, headers: corsHeaders() });
  }

  if (!authorize(request, env)) {
    return json({ ok: false, error: "Unauthorized" }, 401);
  }

  if (request.method === "POST" && url.pathname === "/v1/welcome") {
    const body = await request.json();
    const result = await handleWelcome(env, body);
    return json(result, result.ok ? 200 : 400);
  }

  if (request.method === "POST" && url.pathname === "/v1/sync") {
    const body = await request.json();
    const result = await handleSync(env, body);
    return json(result, result.ok ? 200 : 400);
  }

  if (request.method === "POST" && url.pathname === "/v1/daily-now") {
    const result = await runDaily(env);
    return json({ ok: true, ...result });
  }

  return json({ ok: false, error: "Not found" }, 404);
}

function authorize(request, env) {
  const expected = (env.HOOK_SECRET || "").toString();
  if (!expected) {
    // Allow first deploys without secret only for health; mutating routes need secret.
    return false;
  }
  const got = request.headers.get("X-LorR-Mail-Secret") || "";
  return got === expected;
}

async function handleWelcome(env, body) {
  const sub = normalizeSubscriber(body);
  if (!sub) return { ok: false, error: "Need valid email + userId" };

  await saveSubscriber(env, sub);

  const today = todayManilaYmd();
  const lines = Array.isArray(body.lines) && body.lines.length ? body.lines : MODULE_FALLBACK;
  const sessionCount = Number(body.sessionCount) || 0;

  await sendMail(env, {
    to: sub.email,
    welcome: true,
    displayName: sub.displayName,
    today,
    lines,
    sessionCount,
  });

  sub.welcomeSent = true;
  sub.welcomeSentDate = today;
  await saveSubscriber(env, sub);

  return { ok: true, sent: true, email: sub.email, today };
}

async function handleSync(env, body) {
  const sub = normalizeSubscriber(body);
  if (!sub) return { ok: false, error: "Need valid email + userId" };

  const existing = (await loadSubscriber(env, sub.userId)) || {};
  const merged = {
    ...existing,
    ...sub,
    welcomeSent: existing.welcomeSent === true,
    welcomeSentDate: existing.welcomeSentDate || null,
  };
  await saveSubscriber(env, merged);
  return { ok: true, synced: true, userId: sub.userId, scheduleDate: sub.scheduleDate };
}

async function runDaily(env) {
  const today = todayManilaYmd();
  const list = await listSubscribers(env);
  let sent = 0;
  let skipped = 0;
  const errors = [];

  for (const sub of list) {
    if (!sub || !isUsableEmail(sub.email) || sub.notifyEmail === false) {
      skipped += 1;
      continue;
    }
    // Same Manila day as welcome → skip double send.
    if (sub.welcomeSentDate === today) {
      skipped += 1;
      continue;
    }

    const lines =
      sub.scheduleDate === today && Array.isArray(sub.lines) && sub.lines.length
        ? sub.lines
        : MODULE_FALLBACK;
    const sessionCount = sub.scheduleDate === today ? Number(sub.sessionCount) || 0 : 0;

    try {
      await sendMail(env, {
        to: sub.email,
        welcome: false,
        displayName: sub.displayName || "Player",
        today,
        lines,
        sessionCount,
      });
      sent += 1;
    } catch (err) {
      errors.push({ userId: sub.userId, message: String(err && err.message ? err.message : err) });
    }
  }

  console.log("[LorR] daily", JSON.stringify({ today, scanned: list.length, sent, skipped, errors }));
  return { today, scanned: list.length, sent, skipped, errors };
}

function normalizeSubscriber(body) {
  if (!body || typeof body !== "object") return null;
  const email = normalizeEmail(body.email);
  const userId = (body.userId || "").toString().trim();
  if (!userId || !isUsableEmail(email)) return null;

  const today = todayManilaYmd();
  const lines = Array.isArray(body.lines) ? body.lines.map((l) => String(l)) : [];
  return {
    userId,
    email,
    displayName: (body.displayName || body.name || "Player").toString().slice(0, 64),
    notifyEmail: body.notifyEmail !== false,
    lines,
    sessionCount: Number(body.sessionCount) || 0,
    scheduleDate: (body.date || body.scheduleDate || today).toString(),
    updatedAt: new Date().toISOString(),
  };
}

async function saveSubscriber(env, sub) {
  if (!env.SUBSCRIBERS) throw new Error("KV binding SUBSCRIBERS missing — create KV and set id in wrangler.toml");
  await env.SUBSCRIBERS.put(keyFor(sub.userId), JSON.stringify(sub));
  // Index for listing
  const indexRaw = await env.SUBSCRIBERS.get("index:userIds");
  let ids = [];
  try {
    ids = indexRaw ? JSON.parse(indexRaw) : [];
  } catch {
    ids = [];
  }
  if (!ids.includes(sub.userId)) {
    ids.push(sub.userId);
    await env.SUBSCRIBERS.put("index:userIds", JSON.stringify(ids));
  }
}

async function loadSubscriber(env, userId) {
  if (!env.SUBSCRIBERS) return null;
  const raw = await env.SUBSCRIBERS.get(keyFor(userId));
  if (!raw) return null;
  try {
    return JSON.parse(raw);
  } catch {
    return null;
  }
}

async function listSubscribers(env) {
  if (!env.SUBSCRIBERS) return [];
  const indexRaw = await env.SUBSCRIBERS.get("index:userIds");
  let ids = [];
  try {
    ids = indexRaw ? JSON.parse(indexRaw) : [];
  } catch {
    ids = [];
  }
  const out = [];
  for (const id of ids) {
    const sub = await loadSubscriber(env, id);
    if (sub) out.push(sub);
  }
  return out;
}

function keyFor(userId) {
  return "sub:" + userId;
}

async function sendMail(env, { to, welcome, displayName, today, lines, sessionCount }) {
  const apiKey = env.SENDGRID_API_KEY;
  if (!apiKey) throw new Error("SENDGRID_API_KEY secret not set");

  const fromEmail = env.FROM_EMAIL || "buenaventura.aristotle.cortez@gmail.com";
  const fromName = env.FROM_NAME || "LorR";
  const pretty = prettyManilaDate(today);
  const who = displayName || "Player";
  const summary =
    sessionCount <= 0
      ? "No session slots listed for today — check the calendar in LorR."
      : sessionCount === 1
        ? "You have 1 session planned today."
        : `You have ${sessionCount} sessions planned today.`;

  const title = welcome ? "Welcome to LorR" : "LorR — Today's schedule";
  const subject = welcome
    ? `Welcome to LorR — today's schedule (${pretty})`
    : `LorR — Today's schedule (${pretty})`;
  const intro = welcome
    ? `Hi ${who}, welcome to LorR. Here is your training schedule for today.`
    : `${who} · ${pretty}`;

  const text = [
    title,
    intro,
    welcome ? pretty : null,
    "",
    ...lines.map((l) => (String(l).startsWith("•") ? l : `• ${l}`)),
    "",
    summary,
    "",
    "Open LorR on your headset when you are ready to train.",
    welcome ? "You'll also get this schedule by email every morning at 8:00 AM (Manila)." : null,
    "",
    "— LorR / TIP Clinic",
  ]
    .filter((x) => x !== null)
    .join("\n");

  const htmlLines = lines
    .map((l) => `<li>${escapeHtml(String(l).replace(/^•\s*/, ""))}</li>`)
    .join("");
  const html = `
    <div style="font-family:Arial,sans-serif;color:#123055;line-height:1.45">
      <h2 style="margin:0 0 8px">${escapeHtml(title)}</h2>
      <p style="margin:0 0 8px">${escapeHtml(intro)}</p>
      ${welcome ? `<p style="margin:0 0 16px"><strong>${escapeHtml(pretty)}</strong></p>` : ""}
      <ul style="padding-left:18px;margin:0 0 16px">${htmlLines}</ul>
      <p style="margin:0 0 12px">${escapeHtml(summary)}</p>
      <p style="margin:0;color:#556">Open LorR on your headset when you are ready to train.</p>
      ${
        welcome
          ? `<p style="margin:12px 0 0;color:#556">You'll also get this schedule by email every morning at 8:00 AM (Manila).</p>`
          : ""
      }
      <p style="margin:16px 0 0;color:#889">— LorR / TIP Clinic</p>
    </div>`;

  const res = await fetch("https://api.sendgrid.com/v3/mail/send", {
    method: "POST",
    headers: {
      Authorization: "Bearer " + apiKey,
      "Content-Type": "application/json",
    },
    body: JSON.stringify({
      personalizations: [{ to: [{ email: to }] }],
      from: { email: fromEmail, name: fromName },
      subject,
      content: [
        { type: "text/plain", value: text },
        { type: "text/html", value: html },
      ],
    }),
  });

  if (!res.ok) {
    const body = await res.text();
    throw new Error("SendGrid " + res.status + ": " + body.slice(0, 300));
  }
}

function todayManilaYmd() {
  return new Intl.DateTimeFormat("en-CA", {
    timeZone: "Asia/Manila",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(new Date());
}

function prettyManilaDate(ymd) {
  const [y, m, d] = ymd.split("-").map((n) => parseInt(n, 10));
  const utc = new Date(Date.UTC(y, m - 1, d, 4, 0, 0));
  return new Intl.DateTimeFormat("en-US", {
    timeZone: "Asia/Manila",
    weekday: "short",
    month: "short",
    day: "numeric",
  }).format(utc);
}

function normalizeEmail(raw) {
  return (raw || "").toString().trim().toLowerCase();
}

function isUsableEmail(email) {
  return !!email && email.includes("@") && email.includes(".");
}

function escapeHtml(s) {
  return String(s)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function json(obj, status = 200) {
  return new Response(JSON.stringify(obj), {
    status,
    headers: { "Content-Type": "application/json", ...corsHeaders() },
  });
}

function corsHeaders() {
  return {
    "Access-Control-Allow-Origin": "*",
    "Access-Control-Allow-Headers": "Content-Type, X-LorR-Mail-Secret",
    "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  };
}
