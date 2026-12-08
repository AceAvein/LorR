# LorR schedule email (Cloudflare Worker + SendGrid)

**Free** (no Firebase Blaze). Welcome on create + daily **08:00 Asia/Manila**.

From: `LorR <lorr@tipclinic.com>`

## One-time setup

1. Create a free [Cloudflare](https://dash.cloudflare.com) account  
2. Install deps and login:

```powershell
cd C:\Users\aris2\Documents\LorR\cloudflare-email
npm install
npx wrangler login
```

3. Create KV and paste the **id** into `wrangler.toml` (`id` + `preview_id`):

```powershell
npx wrangler kv namespace create SUBSCRIBERS
```

4. Secrets:

```powershell
npx wrangler secret put SENDGRID_API_KEY
# paste SendGrid key

npx wrangler secret put HOOK_SECRET
# paste any long random string, e.g. lorr-mail-2026-xyz
```

5. Deploy:

```powershell
npx wrangler deploy
```

Copy the Worker URL (like `https://lorr-schedule-email.<you>.workers.dev`).

6. Unity — edit `Assets/Scripts (Alyza)/ScheduleEmailClient.cs`:
   - `WorkerBaseUrl` = that URL (no trailing slash)
   - `HookSecret` = same as `HOOK_SECRET`

## Test

```powershell
# health (no secret)
curl https://lorr-schedule-email.<you>.workers.dev/health

# force daily batch
curl -X POST https://lorr-schedule-email.<you>.workers.dev/v1/daily-now -H "X-LorR-Mail-Secret: YOUR_HOOK_SECRET"
```

Or create a player in Unity with email → welcome mail.

## Firebase functions folder

`functions/` (Firebase) is optional now. Prefer this Cloudflare path while the project is on Spark.
