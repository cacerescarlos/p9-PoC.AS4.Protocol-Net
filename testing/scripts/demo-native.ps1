# AS4 Native Processing - Complete Demo Script (PowerShell)

param(
    [string]$ApiUrl = "http://localhost:5000"
)

$ErrorActionPreference = "Continue"
$ScriptDir = $PSScriptRoot
$SamplesDir = Join-Path $ScriptDir "..\samples\messages"

function Print-Section {
    param([string]$Title)
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host $Title -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host ""
}

function Print-Step {
    param([string]$Message)
    Write-Host "▶ $Message" -ForegroundColor Blue
}

function Wait-User {
    Write-Host "Press Enter to continue..." -ForegroundColor Yellow
    Read-Host
}

Clear-Host
Write-Host @"
   ___   _____ _  _     _   _       _   _           
  / _ \ / ____| || |   | \ | |     | | (_)          
 / /_\ \ (___ | || |_  |  \| | __ _| |_ ___   _____ 
 |  _  |\___ \|__   _| | . ` |/ _` | __| \ \ / / _ \
 | | | |____) |  | |   | |\  | (_| | |_| |\ V /  __/
 \_| |_/_____/   |_|   |_| \_|\__,_|\__|_| \_/ \___|
                                                     
 Native Processing - Complete Demo
"@ -ForegroundColor Green

Write-Host "API URL: $ApiUrl"
Write-Host "Samples: $SamplesDir"
Write-Host ""

# Check server
Print-Step "Checking server availability..."
try {
    $null = Invoke-WebRequest -Uri "$ApiUrl/api/as4/native/health" -Method GET -UseBasicParsing
    Write-Host "✓ Server is running" -ForegroundColor Green
} catch {
    Write-Host "⚠ Server is not responding. Please start the API first:" -ForegroundColor Yellow
    Write-Host "  cd POC.AS4.Protocol.API && dotnet run"
    exit 1
}
Wait-User

# Demo Flow

Print-Section "1. HEALTH CHECK - System Status"
Print-Step "GET /api/as4/native/health"
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/health" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "2. PARSE - Extract Message Information"
Print-Step "POST /api/as4/native/parse"
Write-Host "Parsing eDelivery message (without processing)..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/parse" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "3. VALIDATE STRUCTURE - XML Schema Validation"
Print-Step "POST /api/as4/native/validate-structure"
Write-Host "Validating XML structure..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/validate-structure" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "4. VALIDATE PROFILE - eDelivery Rules"
Print-Step "POST /api/as4/native/validate-profile?profile=eDelivery"
Write-Host "Validating against eDelivery profile..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/validate-profile?profile=eDelivery" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "5. VALIDATE PROFILE - PEPPOL Rules"
Print-Step "POST /api/as4/native/validate-profile?profile=PEPPOL"
Write-Host "Validating PEPPOL message against its profile..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/validate-profile?profile=PEPPOL" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\PEPPOL-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "6. CROSS-VALIDATION - Wrong Profile (Expected Errors)"
Print-Step "POST /api/as4/native/validate-profile?profile=PEPPOL"
Write-Host "Trying to validate eDelivery message as PEPPOL (should fail)..."
try {
    Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/validate-profile?profile=PEPPOL" `
        -Method POST `
        -ContentType "application/soap+xml" `
        -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
} catch {
    $_.Exception.Response | ConvertTo-Json
}
Write-Host ""
Write-Host "Note: Errors are expected - this demonstrates profile validation" -ForegroundColor Yellow
Wait-User

Print-Section "7. PROCESS - Complete Flow (eDelivery)"
Print-Step "POST /api/as4/native/process"
Write-Host "Processing eDelivery message (parse → validate → store → receipt)..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/process" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "8. PROCESS - Complete Flow (PEPPOL)"
Print-Step "POST /api/as4/native/process"
Write-Host "Processing PEPPOL message..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/process" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\PEPPOL-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "9. PROCESS - Complete Flow (Generic)"
Print-Step "POST /api/as4/native/process"
Write-Host "Processing Generic message..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/process" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\Generic-UserMessage-Simple.xml" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "10. GENERATE RECEIPT - Manual Receipt Generation"
Print-Step "POST /api/as4/native/generate-receipt?messageId=msg-edelivery-001@example.com"
Write-Host "Generating AS4 Receipt for eDelivery message..."
$receiptResponse = Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/generate-receipt?messageId=msg-edelivery-001@example.com" `
    -Method POST `
    -ContentType "application/soap+xml" `
    -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml"

$receiptResponse | ConvertTo-Json -Depth 10

if ($receiptResponse.receiptXml) {
    $receiptResponse.receiptXml | Out-File "$SamplesDir\generated-receipt-demo.xml" -Encoding UTF8
    Write-Host ""
    Write-Host "✓ Receipt saved to: generated-receipt-demo.xml" -ForegroundColor Green
}
Wait-User

Print-Section "11. STORAGE STATS - Message Statistics"
Print-Step "GET /api/as4/native/storage/stats"
Write-Host "Getting message statistics..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/storage/stats?fromDate=2025-11-13T00:00:00Z&toDate=2025-11-13T23:59:59Z" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "12. STORAGE SEARCH - Find Messages"
Print-Step "POST /api/as4/native/storage/search"
Write-Host "Searching for all processed messages..."
$searchBody = @{
    fromDate = "2025-11-13T00:00:00Z"
    maxResults = 10
} | ConvertTo-Json

Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/storage/search" `
    -Method POST `
    -ContentType "application/json" `
    -Body $searchBody | ConvertTo-Json -Depth 10
Wait-User

Print-Section "13. STORAGE MESSAGE - Get Specific Message"
Print-Step "GET /api/as4/native/storage/message/msg-edelivery-001@example.com"
Write-Host "Getting eDelivery message details..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/storage/message/msg-edelivery-001@example.com" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "14. STORAGE HISTORY - Message State Transitions"
Print-Step "GET /api/as4/native/storage/message/msg-edelivery-001@example.com/history"
Write-Host "Getting message processing history..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/storage/message/msg-edelivery-001@example.com/history" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "15. CERTIFICATES - List Available Certificates"
Print-Step "GET /api/as4/native/certificates"
Write-Host "Listing configured certificates..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/certificates" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "16. SECURITY - Signature Algorithms"
Print-Step "GET /api/as4/native/security/signature/algorithms"
Write-Host "Getting supported signature algorithms..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/security/signature/algorithms" | ConvertTo-Json -Depth 10
Wait-User

Print-Section "17. SECURITY - Encryption Algorithms"
Print-Step "GET /api/as4/native/security/encryption/algorithms"
Write-Host "Getting supported encryption algorithms..."
Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/security/encryption/algorithms" | ConvertTo-Json -Depth 10

Print-Section "DEMO COMPLETE!"
Write-Host @"
╔═══════════════════════════════════════════╗
║                                           ║
║   ✓ All endpoints demonstrated            ║
║   ✓ 3 messages processed                  ║
║   ✓ Receipts generated                    ║
║   ✓ Storage and auditing shown            ║
║                                           ║
║   Next steps:                             ║
║   - Configure certificates                ║
║   - Enable message signing                ║
║   - Enable message encryption             ║
║                                           ║
╚═══════════════════════════════════════════╝
"@ -ForegroundColor Green

Write-Host ""
Write-Host "Demo artifacts:"
Write-Host "  - Generated receipt: $SamplesDir\generated-receipt-demo.xml"
Write-Host ""
Write-Host "For more details, see:"
Write-Host "  - DEMO-GUIDE.md - Complete documentation"
Write-Host "  - TEST-COMMANDS.md - Individual commands"
Write-Host "  - JSON-EXAMPLES.md - Payload examples"
Write-Host ""
