/**
 * LorR schedule emails via SendGrid.
 *
 * - Welcome: on users/{id} create/update when email + notifyEmail are set (includes today's schedule)
 * - Daily: every day 08:00 Asia/Manila
 *
 * Setup:
 *   cd functions && npm install
 *   firebase login && firebase use lorr-972c5
 *   firebase functions:secrets:set SENDGRID_API_KEY
 *   firebase deploy --only functions
 *
 * Never put the SendGrid key in the Unity app.
 */

const { onSchedule } = require("firebase-functions/v2/scheduler");
const { onRequest } = require("firebase-functions/v2/https");
const { onDocumentWritten } = require("firebase-functions/v2/firestore");
const { defineSecret } = require("firebase-functions/params");
const { initializeApp } = require("firebase-admin/app");
const { getFirestore, FieldValue } = require("firebase-admin/firestore");
const sgMail = require("@sendgrid/mail");

initializeApp();

const sendgridApiKey = defineSecret("SENDGRID_API_KEY");
const FROM_EMAIL = "lorr@tipclinic.com";
const FROM_NAME = "LorR";

const MODULE_ORDER = [
  "reactionLight",
  "ballDrop",
  "objectPlacement",
  "penTrace",
];

const MODULE_NAMES = {
  reactionLight: "Reaction Light",
  ballDrop: "Ball Drop",
  objectPlacement: "Object Placement",
  penTrace: "Pen Trace",
};

function sleep(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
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

function manilaYmdFromTimestamp(ts) {
  if (!ts) return null;
  const date = typeof ts.toDate === "function" ? ts.toDate() : new Date(ts);
  if (Number.isNaN(date.getTime())) return null;
  return new Intl.DateTimeFormat("en-CA", {
    timeZone: "Asia/Manila",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(date);
}

function normalizeEmail(raw) {
  return (raw || "").toString().trim().toLowerCase();
}

function isUsableEmail(email) {
  return !!email && email.includes("@") && email.includes(".");
}

function formatLine(moduleId, day) {
  const name = MODULE_NAMES[moduleId] || moduleId;
  if (!day) return `• ${name} · —`;

  const type = (day.type || "").toString().toLowerCase();
  const phase = day.phase || 1;
  const slot = day.slot || 0;

  if (type === "rest") {
    return `• ${name} · Rest Day`;
  }

  if (slot > 0) {
    return `• ${name} · Phase ${phase} · Session ${slot}`;
  }

  return `• ${name} · Phase ${phase}`;
}

async function buildScheduleLines(db, profileId, today) {
  const snap = await db
    .collection("users")
    .doc(profileId)
    .collection("clinicSchedule")
    .where("date", "==", today)
    .get();

  const byModule = {};
  snap.forEach((doc) => {
    const data = doc.data() || {};
    const moduleId = data.moduleId || "_";
    byModule[moduleId] = data;
  });

  const lines = [];
  let sessionCount = 0;
  let foundAny = false;
  for (const moduleId of MODULE_ORDER) {
    const day = byModule[moduleId];
    if (day) foundAny = true;
    lines.push(formatLine(moduleId, day));
    const type = day ? (day.type || "").toString().toLowerCase() : "";
    if (day && type !== "rest" && (day.slot || 0) > 0) {
      sessionCount += 1;
    }
  }

  return { lines, sessionCount, foundAny };
}

/** Unity writes clinicSchedule right after the user doc — wait briefly so welcome has real rows. */
async function buildScheduleLinesWithRetry(db, profileId, today) {
  let last = await buildScheduleLines(db, profileId, today);
  if (last.foundAny) return last;

  for (let i = 0; i < 6; i++) {
    await sleep(2000);
    last = await buildScheduleLines(db, profileId, today);
    if (last.foundAny) return last;
  }
  return last;
}

function escapeHtml(s) {
  return String(s)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function buildScheduleEmail({ displayName, today, lines, sessionCount, welcome }) {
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
    ...lines,
    "",
    summary,
    "",
    "Open LorR on your headset when you are ready to train.",
    welcome ? "You'll also get this schedule by email every morning at 8:00 AM (Manila)." : null,
    "",
    "— LorR / TIP Clinic",
  ]
    .filter((line) => line !== null)
    .join("\n");

  const htmlLines = lines.map((l) => `<li>${escapeHtml(l.replace(/^•\s*/, ""))}</li>`).join("");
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
    </div>
  `;

  return { text, html, subject };
}

async function sendOneScheduleEmail(apiKey, { to, displayName, today, lines, sessionCount, welcome }) {
  sgMail.setApiKey(apiKey);
  const { text, html, subject } = buildScheduleEmail({
    displayName,
    today,
    lines,
    sessionCount,
    welcome,
  });

  await sgMail.send({
    to,
    from: { email: FROM_EMAIL, name: FROM_NAME },
    subject,
    text,
    html,
  });
}

async function sendWelcomeForUser(apiKey, userId, user) {
  const email = normalizeEmail(user.email);
  if (!isUsableEmail(email)) {
    return { sent: false, reason: "no-email" };
  }
  if (user.notifyEmail !== true) {
    return { sent: false, reason: "notify-off" };
  }
  if (user.welcomeEmailSent === true) {
    return { sent: false, reason: "already-sent" };
  }

  const db = getFirestore();
  const today = todayManilaYmd();
  const { lines, sessionCount, foundAny } = await buildScheduleLinesWithRetry(db, userId, today);

  await sendOneScheduleEmail(apiKey, {
    to: email,
    displayName: user.displayName || user.name || "Player",
    today,
    lines,
    sessionCount,
    welcome: true,
  });

  await db.collection("users").doc(userId).set(
    {
      welcomeEmailSent: true,
      welcomeEmailSentAt: FieldValue.serverTimestamp(),
    },
    { merge: true }
  );

  return { sent: true, today, sessionCount, foundAny, email };
}

async function sendDailyForAllUsers(apiKey) {
  sgMail.setApiKey(apiKey);
  const db = getFirestore();
  const today = todayManilaYmd();

  const usersSnap = await db
    .collection("users")
    .where("notifyEmail", "==", true)
    .get();

  let sent = 0;
  let skipped = 0;
  const errors = [];

  for (const doc of usersSnap.docs) {
    const user = doc.data() || {};
    const email = normalizeEmail(user.email);
    if (!isUsableEmail(email)) {
      skipped += 1;
      continue;
    }

    // Same Manila day as welcome → skip so create-before-8am does not get two mails.
    const welcomeDay = manilaYmdFromTimestamp(user.welcomeEmailSentAt);
    if (welcomeDay && welcomeDay === today) {
      skipped += 1;
      continue;
    }

    try {
      const { lines, sessionCount } = await buildScheduleLines(db, doc.id, today);
      await sendOneScheduleEmail(apiKey, {
        to: email,
        displayName: user.displayName || user.name || "Player",
        today,
        lines,
        sessionCount,
        welcome: false,
      });
      sent += 1;
    } catch (err) {
      errors.push({ userId: doc.id, message: String(err && err.message ? err.message : err) });
    }
  }

  return { today, scanned: usersSnap.size, sent, skipped, errors };
}

/** Welcome + today's schedule when a user doc gets a usable email. */
exports.sendWelcomeScheduleEmail = onDocumentWritten(
  {
    document: "users/{userId}",
    secrets: [sendgridApiKey],
    region: "asia-east1",
    timeoutSeconds: 120,
    memory: "256MiB",
  },
  async (event) => {
    const after = event.data && event.data.after;
    if (!after || !after.exists) return null;

    const user = after.data() || {};
    if (user.welcomeEmailSent === true) return null;
    if (user.notifyEmail !== true) return null;
    if (!isUsableEmail(normalizeEmail(user.email))) return null;

    try {
      const result = await sendWelcomeForUser(sendgridApiKey.value(), after.id, user);
      console.log("[LorR] Welcome email", after.id, JSON.stringify(result));
      return result;
    } catch (err) {
      console.error("[LorR] Welcome email failed", after.id, err);
      throw err;
    }
  }
);

/** Production: every day 08:00 Asia/Manila */
exports.sendDailyScheduleEmails = onSchedule(
  {
    schedule: "0 8 * * *",
    timeZone: "Asia/Manila",
    secrets: [sendgridApiKey],
    region: "asia-east1",
    timeoutSeconds: 300,
    memory: "256MiB",
  },
  async () => {
    const result = await sendDailyForAllUsers(sendgridApiKey.value());
    console.log("[LorR] Daily schedule email result", JSON.stringify(result));
    return result;
  }
);

/** Manual test: send daily batch now. */
exports.sendDailyScheduleEmailsNow = onRequest(
  {
    secrets: [sendgridApiKey],
    region: "asia-east1",
    timeoutSeconds: 300,
    memory: "256MiB",
  },
  async (req, res) => {
    try {
      const result = await sendDailyForAllUsers(sendgridApiKey.value());
      res.status(200).json({ ok: true, ...result });
    } catch (err) {
      console.error(err);
      res.status(500).json({ ok: false, error: String(err && err.message ? err.message : err) });
    }
  }
);

/**
 * Manual test: force welcome for one user id.
 * POST ?userId=PROFILE_ID  (also clears welcomeEmailSent so it can resend)
 */
exports.sendWelcomeScheduleEmailNow = onRequest(
  {
    secrets: [sendgridApiKey],
    region: "asia-east1",
    timeoutSeconds: 120,
    memory: "256MiB",
  },
  async (req, res) => {
    try {
      const userId = (req.query.userId || req.body?.userId || "").toString().trim();
      if (!userId) {
        res.status(400).json({ ok: false, error: "Missing userId" });
        return;
      }

      const db = getFirestore();
      const ref = db.collection("users").doc(userId);
      const snap = await ref.get();
      if (!snap.exists) {
        res.status(404).json({ ok: false, error: "User not found" });
        return;
      }

      await ref.set({ welcomeEmailSent: false }, { merge: true });
      const user = { ...(snap.data() || {}), welcomeEmailSent: false };
      const result = await sendWelcomeForUser(sendgridApiKey.value(), userId, user);
      res.status(200).json({ ok: true, userId, ...result });
    } catch (err) {
      console.error(err);
      res.status(500).json({ ok: false, error: String(err && err.message ? err.message : err) });
    }
  }
);
