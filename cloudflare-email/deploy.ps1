# Deploy LorR schedule-email Worker (Cloudflare + SendGrid)
# Run in a normal PowerShell window:
#   cd C:\Users\aris2\Documents\LorR\cloudflare-email
#   .\deploy.ps1

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

npm install
npx wrangler login

Write-Host ""
Write-Host "Create KV if you have not yet, then paste id into wrangler.toml:"
Write-Host "  npx wrangler kv namespace create SUBSCRIBERS"
Write-Host ""
$continue = Read-Host "Press Enter after wrangler.toml has a real KV id (or type skip to abort)"
if ($continue -eq "skip") { exit 1 }

Write-Host "Set SENDGRID_API_KEY..."
npx wrangler secret put SENDGRID_API_KEY

Write-Host "Set HOOK_SECRET (any long random string — same value goes in Unity ScheduleEmailClient.HookSecret)..."
npx wrangler secret put HOOK_SECRET

npx wrangler deploy

Write-Host ""
Write-Host "Done. Paste Worker URL + HOOK_SECRET into Assets/Scripts (Alyza)/ScheduleEmailClient.cs"
