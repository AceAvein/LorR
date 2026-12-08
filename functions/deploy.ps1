# LorR Cloud Functions deploy (welcome + 8am schedule emails)
# Run in a normal PowerShell window (not the agent non-interactive shell):
#   cd C:\Users\aris2\Documents\LorR\functions
#   .\deploy.ps1

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
Set-Location ..

Write-Host "Installing firebase-tools if needed..."
npm install --prefix functions --silent 2>$null
npx --yes firebase-tools@13 login
npx --yes firebase-tools@13 use lorr-972c5

Write-Host ""
Write-Host "Set SendGrid secret (paste a NEW SG. key; revoke any key shared in chat)."
npx --yes firebase-tools@13 functions:secrets:set SENDGRID_API_KEY

Write-Host ""
Write-Host "Deploying functions..."
npx --yes firebase-tools@13 deploy --only functions

Write-Host ""
Write-Host "Done. Create a player with email in Unity to get the welcome mail."
Write-Host "Or test: https://asia-east1-lorr-972c5.cloudfunctions.net/sendWelcomeScheduleEmailNow?userId=PROFILE_ID"
