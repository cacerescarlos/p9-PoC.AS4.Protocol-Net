# AS4 Native Endpoints - PowerShell Test Script

param(
    [string]$ApiUrl = "http://localhost:5000"
)

$ErrorActionPreference = "Continue"
$ScriptDir = $PSScriptRoot
$SamplesDir = Join-Path $ScriptDir "..\samples\messages"

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "AS4 Native Endpoints - Test Suite" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "API URL: $ApiUrl"
Write-Host "Samples Directory: $SamplesDir"
Write-Host ""

function Print-Result {
    param([bool]$Success, [string]$Message)
    if ($Success) {
        Write-Host "✓ $Message" -ForegroundColor Green
    } else {
        Write-Host "✗ $Message" -ForegroundColor Red
    }
}

# Test 1: Verificar servidor
Write-Host "Test 1: Checking server availability..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$ApiUrl/api/as4/native/info" -Method GET -ErrorAction Stop
    Print-Result $true "Server is running"
} catch {
    Print-Result $false "Server is not responding"
    Write-Host "Please start the API server first: dotnet run" -ForegroundColor Red
    exit 1
}
Write-Host ""

# Test 2: Enviar mensaje eDelivery
Write-Host "Test 2: Sending eDelivery message..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$ApiUrl/api/as4/native/send" `
        -Method POST `
        -ContentType "application/soap+xml; charset=utf-8" `
        -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml" `
        -ErrorAction Stop
    Print-Result ($response.StatusCode -eq 200) "eDelivery message sent successfully"
} catch {
    Print-Result $false "Failed to send eDelivery message"
}
Write-Host ""

# Test 3: Enviar mensaje PEPPOL
Write-Host "Test 3: Sending PEPPOL message..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$ApiUrl/api/as4/native/send" `
        -Method POST `
        -ContentType "application/soap+xml; charset=utf-8" `
        -InFile "$SamplesDir\PEPPOL-UserMessage-Simple.xml" `
        -ErrorAction Stop
    Print-Result ($response.StatusCode -eq 200) "PEPPOL message sent successfully"
} catch {
    Print-Result $false "Failed to send PEPPOL message"
}
Write-Host ""

# Test 4: Enviar mensaje Generic
Write-Host "Test 4: Sending Generic message..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$ApiUrl/api/as4/native/send" `
        -Method POST `
        -ContentType "application/soap+xml; charset=utf-8" `
        -InFile "$SamplesDir\Generic-UserMessage-Simple.xml" `
        -ErrorAction Stop
    Print-Result ($response.StatusCode -eq 200) "Generic message sent successfully"
} catch {
    Print-Result $false "Failed to send Generic message"
}
Write-Host ""

# Test 5: Consultar mensaje
Write-Host "Test 5: Querying eDelivery message..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/messages/msg-edelivery-001@example.com" `
        -Method GET `
        -Headers @{"Accept"="application/json"} `
        -ErrorAction Stop
    Print-Result $true "eDelivery message retrieved successfully"
} catch {
    Print-Result $false "Failed to retrieve eDelivery message"
}
Write-Host ""

# Test 6: Buscar mensajes
Write-Host "Test 6: Searching messages..." -ForegroundColor Yellow
try {
    $body = @{
        maxResults = 10
        skip = 0
    } | ConvertTo-Json

    $response = Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/messages/search" `
        -Method POST `
        -ContentType "application/json" `
        -Body $body `
        -ErrorAction Stop
    Print-Result $true "Message search successful"
} catch {
    Print-Result $false "Failed to search messages"
}
Write-Host ""

# Test 7: Obtener estadísticas
Write-Host "Test 7: Getting statistics..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$ApiUrl/api/as4/native/stats" `
        -Method GET `
        -Headers @{"Accept"="application/json"} `
        -ErrorAction Stop
    Print-Result $true "Statistics retrieved successfully"
} catch {
    Print-Result $false "Failed to retrieve statistics"
}
Write-Host ""

# Test 8: Validar mensaje
Write-Host "Test 8: Validating message..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$ApiUrl/api/as4/native/validate" `
        -Method POST `
        -ContentType "application/soap+xml; charset=utf-8" `
        -InFile "$SamplesDir\eDelivery-UserMessage-Simple.xml" `
        -ErrorAction Stop
    Print-Result ($response.StatusCode -eq 200) "Message validation successful"
} catch {
    Print-Result $false "Message validation failed"
}
Write-Host ""

# Test 9: Recibir mensaje
Write-Host "Test 9: Receiving message..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$ApiUrl/api/as4/native/receive" `
        -Method POST `
        -ContentType "application/soap+xml; charset=utf-8" `
        -InFile "$SamplesDir\Generic-UserMessage-Simple.xml" `
        -ErrorAction Stop
    Print-Result ($response.StatusCode -eq 200) "Message received successfully"
} catch {
    Print-Result $false "Failed to receive message"
}
Write-Host ""

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Test Suite Completed" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
