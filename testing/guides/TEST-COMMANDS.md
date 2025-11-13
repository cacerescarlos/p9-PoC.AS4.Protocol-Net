# Comandos de Prueba para Endpoints AS4 Native

## Variables de Entorno
```bash
export API_URL="http://localhost:5000"
export SAMPLES_DIR="./SampleMessages"
```

## 1. Envío de Mensajes (POST /api/as4/native/send)

### eDelivery Profile
```bash
curl -X POST $API_URL/api/as4/native/send \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  -H "Accept: application/soap+xml" \
  --data-binary @$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml \
  -v
```

### PEPPOL Profile
```bash
curl -X POST $API_URL/api/as4/native/send \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  -H "Accept: application/soap+xml" \
  --data-binary @$SAMPLES_DIR/PEPPOL-UserMessage-Simple.xml \
  -v
```

### Generic Profile
```bash
curl -X POST $API_URL/api/as4/native/send \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  -H "Accept: application/soap+xml" \
  --data-binary @$SAMPLES_DIR/Generic-UserMessage-Simple.xml \
  -v
```

## 2. Recepción de Mensajes (POST /api/as4/native/receive)

### Recibir mensaje eDelivery
```bash
curl -X POST $API_URL/api/as4/native/receive \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  -H "Accept: application/soap+xml" \
  --data-binary @$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml \
  -v
```

### Recibir mensaje PEPPOL
```bash
curl -X POST $API_URL/api/as4/native/receive \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  -H "Accept: application/soap+xml" \
  --data-binary @$SAMPLES_DIR/PEPPOL-UserMessage-Simple.xml \
  -v
```

### Recibir mensaje Generic
```bash
curl -X POST $API_URL/api/as4/native/receive \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  -H "Accept: application/soap+xml" \
  --data-binary @$SAMPLES_DIR/Generic-UserMessage-Simple.xml \
  -v
```

## 3. Consulta de Mensajes (GET /api/as4/native/messages/{messageId})

```bash
# Consultar mensaje eDelivery enviado
curl -X GET $API_URL/api/as4/native/messages/msg-edelivery-001@example.com \
  -H "Accept: application/json" \
  -v

# Consultar mensaje PEPPOL enviado
curl -X GET $API_URL/api/as4/native/messages/peppol-msg-001@example.com \
  -H "Accept: application/json" \
  -v

# Consultar mensaje Generic enviado
curl -X GET $API_URL/api/as4/native/messages/generic-msg-001@example.com \
  -H "Accept: application/json" \
  -v
```

## 4. Búsqueda de Mensajes (POST /api/as4/native/messages/search)

### Buscar todos los mensajes
```bash
curl -X POST $API_URL/api/as4/native/messages/search \
  -H "Content-Type: application/json" \
  -d '{
    "maxResults": 10,
    "skip": 0
  }' \
  -v
```

### Buscar mensajes por Party ID
```bash
curl -X POST $API_URL/api/as4/native/messages/search \
  -H "Content-Type: application/json" \
  -d '{
    "partyId": "sender-party-001",
    "maxResults": 10
  }' \
  -v
```

### Buscar mensajes por rango de fechas
```bash
curl -X POST $API_URL/api/as4/native/messages/search \
  -H "Content-Type: application/json" \
  -d '{
    "fromDate": "2025-11-13T00:00:00Z",
    "toDate": "2025-11-13T23:59:59Z",
    "maxResults": 50
  }' \
  -v
```

## 5. Estado de Mensajes (GET /api/as4/native/messages/{messageId}/status)

```bash
curl -X GET $API_URL/api/as4/native/messages/msg-edelivery-001@example.com/status \
  -H "Accept: application/json" \
  -v
```

## 6. Historial de Transiciones (GET /api/as4/native/messages/{messageId}/history)

```bash
curl -X GET $API_URL/api/as4/native/messages/msg-edelivery-001@example.com/history \
  -H "Accept: application/json" \
  -v
```

## 7. Estadísticas (GET /api/as4/native/stats)

```bash
curl -X GET "$API_URL/api/as4/native/stats?fromDate=2025-11-13T00:00:00Z&toDate=2025-11-13T23:59:59Z" \
  -H "Accept: application/json" \
  -v
```

## 8. Información del Sistema (GET /api/as4/native/info)

```bash
curl -X GET $API_URL/api/as4/native/info \
  -H "Accept: application/json" \
  -v
```

## 9. Validación de Mensajes (POST /api/as4/native/validate)

```bash
curl -X POST $API_URL/api/as4/native/validate \
  -H "Content-Type: application/soap+xml; charset=utf-8" \
  --data-binary @$SAMPLES_DIR/eDelivery-UserMessage-Simple.xml \
  -v
```

## PowerShell (Windows)

### Variables
```powershell
$API_URL = "http://localhost:5000"
$SAMPLES_DIR = ".\SampleMessages"
```

### Enviar mensaje eDelivery
```powershell
Invoke-WebRequest -Uri "$API_URL/api/as4/native/send" `
  -Method POST `
  -ContentType "application/soap+xml; charset=utf-8" `
  -InFile "$SAMPLES_DIR\eDelivery-UserMessage-Simple.xml" `
  -Headers @{"Accept"="application/soap+xml"}
```

### Consultar mensaje
```powershell
Invoke-RestMethod -Uri "$API_URL/api/as4/native/messages/msg-edelivery-001@example.com" `
  -Method GET `
  -Headers @{"Accept"="application/json"}
```

### Buscar mensajes
```powershell
$body = @{
    maxResults = 10
    skip = 0
} | ConvertTo-Json

Invoke-RestMethod -Uri "$API_URL/api/as4/native/messages/search" `
  -Method POST `
  -ContentType "application/json" `
  -Body $body
```

## Respuestas Esperadas

### Envío exitoso (200 OK)
```xml
<?xml version="1.0" encoding="UTF-8"?>
<soap:Envelope>
    <soap:Header>
        <eb:Messaging>
            <eb:SignalMessage>
                <eb:MessageInfo>
                    <eb:MessageId>receipt-xyz@example.com</eb:MessageId>
                    <eb:RefToMessageId>msg-edelivery-001@example.com</eb:RefToMessageId>
                </eb:MessageInfo>
                <eb:Receipt>...</eb:Receipt>
            </eb:SignalMessage>
        </eb:Messaging>
    </soap:Header>
    <soap:Body/>
</soap:Envelope>
```

### Consulta de mensaje (200 OK)
```json
{
  "success": true,
  "message": {
    "messageId": "msg-edelivery-001@example.com",
    "status": "Sent",
    "timestamp": "2025-11-13T10:00:00Z",
    "fromPartyId": "urn:edelivery:sender:ES12345",
    "toPartyId": "urn:edelivery:receiver:ES67890",
    "service": "urn:edelivery:services:invoice",
    "action": "SubmitInvoice"
  }
}
```

## Notas

- Todos los comandos asumen que el servidor está corriendo en `localhost:5000`
- Los archivos XML deben estar en la carpeta `SampleMessages`
- Para ver detalles completos de la respuesta, usa `-v` (verbose) en curl
- Los Message IDs deben ser únicos; modifica los archivos XML si reutilizas
