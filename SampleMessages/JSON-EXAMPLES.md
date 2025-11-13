# Ejemplos de Payloads JSON para Endpoints AS4 Native

## 1. Búsqueda de Mensajes (POST /api/as4/native/messages/search)

### Búsqueda simple (todos los mensajes)
```json
{
  "maxResults": 10,
  "skip": 0
}
```

### Búsqueda por Party ID
```json
{
  "partyId": "urn:edelivery:sender:ES12345",
  "maxResults": 20,
  "skip": 0
}
```

### Búsqueda por tipo de mensaje
```json
{
  "messageType": "UserMessage",
  "maxResults": 50,
  "skip": 0
}
```

### Búsqueda por rango de fechas
```json
{
  "fromDate": "2025-11-01T00:00:00Z",
  "toDate": "2025-11-30T23:59:59Z",
  "maxResults": 100,
  "skip": 0
}
```

### Búsqueda por servicio
```json
{
  "service": "urn:edelivery:services:invoice",
  "fromDate": "2025-11-13T00:00:00Z",
  "maxResults": 25
}
```

### Búsqueda por estado (Status)
```json
{
  "status": "Sent",
  "fromDate": "2025-11-13T00:00:00Z",
  "maxResults": 50
}
```

**Valores válidos para Status:**
- `Draft` - Borrador
- `Sending` - En proceso de envío
- `Sent` - Enviado
- `Received` - Recibido
- `Processing` - En procesamiento
- `Processed` - Procesado
- `Acknowledged` - Confirmado
- `Error` - Error
- `Retrying` - Reintentando
- `Failed` - Fallido

### Búsqueda combinada completa
```json
{
  "partyId": "urn:edelivery:sender:ES12345",
  "messageType": "UserMessage",
  "service": "urn:edelivery:services:invoice",
  "status": "Sent",
  "fromDate": "2025-11-01T00:00:00Z",
  "toDate": "2025-11-30T23:59:59Z",
  "maxResults": 100,
  "skip": 0
}
```

### Paginación
```json
{
  "maxResults": 25,
  "skip": 0
}
```

Segunda página:
```json
{
  "maxResults": 25,
  "skip": 25
}
```

Tercera página:
```json
{
  "maxResults": 25,
  "skip": 50
}
```

## 2. Ejemplos de Respuestas Esperadas

### Respuesta de búsqueda exitosa
```json
{
  "success": true,
  "totalCount": 3,
  "results": [
    {
      "messageId": "msg-edelivery-001@example.com",
      "refToMessageId": null,
      "messageType": "UserMessage",
      "timestamp": "2025-11-13T10:00:00Z",
      "fromPartyId": "urn:edelivery:sender:ES12345",
      "toPartyId": "urn:edelivery:receiver:ES67890",
      "service": "urn:edelivery:services:invoice",
      "action": "SubmitInvoice",
      "status": "Sent",
      "errorMessage": null,
      "payloadCount": 1,
      "totalSizeBytes": 2048
    },
    {
      "messageId": "peppol-msg-001@example.com",
      "refToMessageId": null,
      "messageType": "UserMessage",
      "timestamp": "2025-11-13T10:05:00Z",
      "fromPartyId": "9944:es123456789",
      "toPartyId": "9944:es987654321",
      "service": "busdox-docid-qns::urn:oasis:names:specification:ubl:schema:xsd:Invoice-2::Invoice",
      "action": "busdox-docid-qns::urn:oasis:names:specification:ubl:schema:xsd:Invoice-2::Invoice",
      "status": "Processed",
      "errorMessage": null,
      "payloadCount": 1,
      "totalSizeBytes": 3072
    }
  ]
}
```

### Respuesta de consulta de mensaje individual
```json
{
  "success": true,
  "message": {
    "messageId": "msg-edelivery-001@example.com",
    "conversationId": "conv-edelivery-001",
    "status": "Sent",
    "receivedAt": "2025-11-13T10:00:00Z",
    "processedAt": "2025-11-13T10:00:01Z",
    "fromParty": {
      "partyId": "urn:edelivery:sender:ES12345",
      "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator"
    },
    "toParty": {
      "partyId": "urn:edelivery:receiver:ES67890",
      "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder"
    },
    "service": "urn:edelivery:services:invoice",
    "action": "SubmitInvoice",
    "payloads": [
      {
        "partId": "payload-invoice-001",
        "mimeType": "application/xml",
        "size": 2048
      }
    ]
  }
}
```

### Respuesta de estadísticas
```json
{
  "success": true,
  "stats": {
    "totalMessages": 150,
    "successfulMessages": 142,
    "failedMessages": 8,
    "retryingMessages": 0,
    "messagesByType": {
      "UserMessage": 145,
      "SignalMessage": 5
    },
    "messagesByStatus": {
      "Sent": 100,
      "Processed": 42,
      "Error": 5,
      "Failed": 3
    },
    "periodStart": "2025-11-01T00:00:00Z",
    "periodEnd": "2025-11-30T23:59:59Z",
    "averageProcessingTimeMs": 125.5
  }
}
```

### Respuesta de historial de transiciones
```json
{
  "success": true,
  "messageId": "msg-edelivery-001@example.com",
  "transitionCount": 4,
  "transitions": [
    {
      "from": "Draft",
      "to": "Sending",
      "timestamp": "2025-11-13T10:00:00Z",
      "reason": "Message submitted for sending"
    },
    {
      "from": "Sending",
      "to": "Sent",
      "timestamp": "2025-11-13T10:00:01Z",
      "reason": "Message successfully sent to recipient"
    },
    {
      "from": "Sent",
      "to": "Acknowledged",
      "timestamp": "2025-11-13T10:00:05Z",
      "reason": "Receipt received from recipient"
    }
  ]
}
```

### Respuesta de estado del mensaje
```json
{
  "success": true,
  "messageId": "msg-edelivery-001@example.com",
  "currentStatus": "Sent",
  "lastUpdated": "2025-11-13T10:00:01Z",
  "canRetry": false,
  "retryCount": 0,
  "errorMessage": null
}
```

### Respuesta de validación
```json
{
  "success": true,
  "isValid": true,
  "profile": "eDelivery",
  "errors": [],
  "warnings": [
    "Optional property 'CompressionType' not specified"
  ]
}
```

### Respuesta de error
```json
{
  "success": false,
  "error": "Message not found",
  "errorCode": "MSG_NOT_FOUND",
  "details": "No message found with ID: invalid-msg-id@example.com"
}
```

## 3. Comandos curl completos

### Búsqueda con filtros
```bash
curl -X POST http://localhost:5000/api/as4/native/messages/search \
  -H "Content-Type: application/json" \
  -H "Accept: application/json" \
  -d '{
    "partyId": "urn:edelivery:sender:ES12345",
    "fromDate": "2025-11-13T00:00:00Z",
    "maxResults": 20
  }' | jq .
```

### Estadísticas con rango de fechas
```bash
curl -X GET "http://localhost:5000/api/as4/native/stats?fromDate=2025-11-01T00:00:00Z&toDate=2025-11-30T23:59:59Z" \
  -H "Accept: application/json" | jq .
```

## 4. PowerShell

### Búsqueda de mensajes
```powershell
$body = @{
    partyId = "urn:edelivery:sender:ES12345"
    fromDate = "2025-11-13T00:00:00Z"
    maxResults = 20
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5000/api/as4/native/messages/search" `
  -Method POST `
  -ContentType "application/json" `
  -Body $body | ConvertTo-Json -Depth 10
```

### Consultar estadísticas
```powershell
$fromDate = "2025-11-01T00:00:00Z"
$toDate = "2025-11-30T23:59:59Z"

Invoke-RestMethod -Uri "http://localhost:5000/api/as4/native/stats?fromDate=$fromDate&toDate=$toDate" `
  -Method GET `
  -Headers @{"Accept"="application/json"} | ConvertTo-Json -Depth 10
```

## Notas

- Todos los endpoints retornan JSON con estructura consistente: `{ "success": true/false, ... }`
- Los timestamps deben estar en formato ISO 8601 con timezone UTC
- La paginación usa `skip` (offset) y `maxResults` (limit)
- Los filtros de búsqueda son opcionales y se pueden combinar
- El pipe a `jq .` formatea la respuesta JSON (requiere instalar jq)
