# LorR schedule email (SendGrid) — Firebase Functions

> **Prefer the free Cloudflare Worker** in `../cloudflare-email/` while the Firebase project is on Spark (no Blaze). Use this folder only after upgrading to Blaze.

**From:** `LorR <lorr@tipclinic.com>`

## What gets sent

1. **Welcome (immediate)** — when a Firestore `users/{id}` doc has `email` + `notifyEmail: true` and has not been welcomed yet. Includes **today's clinic schedule**. Sets `welcomeEmailSent: true`.
2. **Daily** — every day at **08:00 Asia/Manila** for all `notifyEmail: true` users. Skips anyone who already got a welcome email **the same Manila calendar day** (avoids double mail if they create before 8am).

## One-time setup

1. [Node 20](https://nodejs.org/) + [Firebase CLI](https://firebase.google.com/docs/cli)
2. Firebase project on **Blaze** (scheduled + Firestore triggers)
3. SendGrid: verify sender `lorr@tipclinic.com`, create Mail Send API key (**not** in Unity)
4. Deploy:

```bash
cd functions
npm install
firebase login
firebase use lorr-972c5
firebase functions:secrets:set SENDGRID_API_KEY
# paste a fresh SG. key (revoke any key that was pasted in chat)
firebase deploy --only functions
```

5. Firebase Console → Functions should show:
   - `sendWelcomeScheduleEmail` (Firestore)
   - `sendDailyScheduleEmails` (scheduled 08:00 Asia/Manila)
   - `sendDailyScheduleEmailsNow` (HTTP test)
   - `sendWelcomeScheduleEmailNow` (HTTP test)

## Manual tests

```bash
# Force welcome for one profile id (resets welcomeEmailSent)
curl -X POST "https://asia-east1-lorr-972c5.cloudfunctions.net/sendWelcomeScheduleEmailNow?userId=PROFILE_ID"

# Send the daily batch now
curl -X POST "https://asia-east1-lorr-972c5.cloudfunctions.net/sendDailyScheduleEmailsNow"
```

## Unity side

- Create Player with EMAIL → upserts `email` + `notifyEmail: true` → Cloud Function sends welcome.
- Empty email → no welcome / no daily mail.
