# 🎯 Guía de Demostración - AS4 Native Processing

## 📋 Índice de Endpoints Disponibles

### 🔧 Core Processing
1. **POST /api/as4/native/process** - Procesamiento completo de mensaje
2. **POST /api/as4/native/parse** - Solo parseo del mensaje

### ✅ Validación
3. **POST /api/as4/native/validate-profile** - Validar perfil específico
4. **POST /api/as4/native/validate-structure** - Validar estructura XML

### 📨 Generación de Respuestas
5. **POST /api/as4/native/generate-receipt** - Generar acuse de recibo

### 💾 Almacenamiento
6. **GET /api/as4/native/storage/stats** - Estadísticas de mensajes
7. **POST /api/as4/native/storage/search** - Buscar mensajes
8. **GET /api/as4/native/storage/message/{messageId}** - Obtener mensaje
9. **GET /api/as4/native/storage/message/{messageId}/history** - Historial de transiciones

### 🔐 Seguridad y Certificados
10. **GET /api/as4/native/certificates** - Listar certificados
11. **GET /api/as4/native/certificates/{thumbprint}/validate** - Validar certificado
12. **GET /api/as4/native/security/signature/algorithms** - Algoritmos de firma
13. **GET /api/as4/native/security/encryption/algorithms** - Algoritmos de cifrado

### 🏥 Sistema
14. **GET /api/as4/native/health** - Estado del sistema

---

## 🚀 Demo Flow - Orden Recomendado

### **Paso 1: Verificar Estado del Sistema**

```bash
# Verificar que el servicio esté funcionando
curl http://localhost:5000/api/as4/native/health | jq .
```

**Respuesta esperada:**
```json
{
  "status": "healthy",
  "timestamp": "2025-11-13T12:00:00Z",
  "version": "1.0.0",
  "components": {
    "messageProcessor": "healthy",
    "messageRepository": "healthy",
    "stateManager": "healthy"
  }
}
```

---

### **Paso 2: Parse - Analizar Estructura del Mensaje**

Este endpoint **solo parsea** el XML y extrae la información sin procesarlo.

```bash
# Parse mensaje eDelivery
curl -X POST http://localhost:5000/api/as4/native/parse \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "messageInfo": {
    "messageId": "msg-edelivery-001@example.com",
    "timestamp": "2025-11-13T10:00:00Z",
    "refToMessageId": null,
    "conversationId": "conv-edelivery-001"
  },
  "parties": {
    "from": {
      "partyId": "urn:edelivery:sender:ES12345",
      "partyIdType": "urn:oasis:names:tc:ebcore:partyid-type:unregistered",
      "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator"
    },
    "to": {
      "partyId": "urn:edelivery:receiver:ES67890",
      "partyIdType": "urn:oasis:names:tc:ebcore:partyid-type:unregistered",
      "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder"
    }
  },
  "collaborationInfo": {
    "service": "urn:edelivery:services:invoice",
    "serviceType": "tc1",
    "action": "SubmitInvoice",
    "conversationId": "conv-edelivery-001"
  },
  "payloads": [
    {
      "href": "cid:payload-invoice-001",
      "mimeType": "application/xml",
      "properties": {
        "CharacterSet": "UTF-8"
      }
    }
  ],
  "messageProperties": {
    "originalSender": "company-a@example.com",
    "finalRecipient": "company-b@example.com"
  }
}
```

**Prueba con otros perfiles:**
```bash
# Parse mensaje PEPPOL
curl -X POST http://localhost:5000/api/as4/native/parse \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/PEPPOL-UserMessage-Simple.xml | jq .

# Parse mensaje Generic
curl -X POST http://localhost:5000/api/as4/native/parse \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/Generic-UserMessage-Simple.xml | jq .
```

---

### **Paso 3: Validate Structure - Validar XML**

Valida que la estructura XML sea correcta según el estándar AS4.

```bash
# Validar estructura del mensaje eDelivery
curl -X POST http://localhost:5000/api/as4/native/validate-structure \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "isValid": true,
  "errors": [],
  "warnings": [],
  "details": {
    "hasMessaging": true,
    "hasUserMessage": true,
    "hasSignalMessage": false,
    "namespaceValid": true,
    "structureValid": true
  }
}
```

**Ejemplo con mensaje inválido:**
```bash
# Crear un mensaje inválido temporal
echo '<?xml version="1.0"?><invalid>test</invalid>' > /tmp/invalid.xml

curl -X POST http://localhost:5000/api/as4/native/validate-structure \
  -H "Content-Type: application/soap+xml" \
  --data-binary @/tmp/invalid.xml | jq .
```

**Respuesta esperada (error):**
```json
{
  "success": false,
  "isValid": false,
  "errors": [
    "Missing required SOAP Envelope",
    "Missing required eb:Messaging header",
    "Invalid namespace declarations"
  ],
  "warnings": []
}
```

---

### **Paso 4: Validate Profile - Validar Perfil Específico**

Valida que el mensaje cumpla con un perfil específico (eDelivery, PEPPOL, Generic).

```bash
# Validar mensaje eDelivery contra su perfil
curl -X POST "http://localhost:5000/api/as4/native/validate-profile?profile=eDelivery" \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "isValid": true,
  "profile": "eDelivery",
  "errors": [],
  "warnings": [
    "Message not signed (signature required in production)",
    "Message not encrypted (encryption recommended)"
  ],
  "validatedRules": [
    "PartyId type format validated",
    "Service type attribute present",
    "Required message properties present",
    "Timestamp format valid",
    "MessageId format valid"
  ]
}
```

**Validar PEPPOL:**
```bash
curl -X POST "http://localhost:5000/api/as4/native/validate-profile?profile=PEPPOL" \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/PEPPOL-UserMessage-Simple.xml | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "isValid": true,
  "profile": "PEPPOL",
  "errors": [],
  "warnings": [
    "Message not signed (signature mandatory in PEPPOL)",
    "CompressionType not specified (gzip recommended)"
  ],
  "validatedRules": [
    "PartyId format: iso6523-actorid-upis validated",
    "Service format: busdox-docid-qns validated",
    "Action format: busdox-docid-qns validated",
    "Required properties: originalSender, finalRecipient present"
  ]
}
```

**Validar con perfil incorrecto (debe fallar):**
```bash
# Intentar validar mensaje eDelivery con perfil PEPPOL
curl -X POST "http://localhost:5000/api/as4/native/validate-profile?profile=PEPPOL" \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml | jq .
```

**Respuesta esperada (errores):**
```json
{
  "success": false,
  "isValid": false,
  "profile": "PEPPOL",
  "errors": [
    "PartyId type must be 'iso6523-actorid-upis', found: 'urn:oasis:names:tc:ebcore:partyid-type:unregistered'",
    "Service must start with 'busdox-docid-qns::', found: 'urn:edelivery:services:invoice'",
    "Action must start with 'busdox-docid-qns::', found: 'SubmitInvoice'"
  ],
  "warnings": []
}
```

---

### **Paso 5: Process - Procesamiento Completo**

Este endpoint realiza el **flujo completo**: parse → validate → store → generate receipt.

```bash
# Procesar mensaje eDelivery
curl -X POST http://localhost:5000/api/as4/native/process \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml | jq .
```

**Respuesta esperada (con Receipt):**
```json
{
  "success": true,
  "messageId": "msg-edelivery-001@example.com",
  "status": "Processed",
  "processedAt": "2025-11-13T12:05:00Z",
  "profile": "eDelivery",
  "receipt": {
    "messageId": "receipt-abc123@server.local",
    "refToMessageId": "msg-edelivery-001@example.com",
    "timestamp": "2025-11-13T12:05:00Z",
    "receiptXml": "<?xml version=\"1.0\"?>..."
  },
  "validationWarnings": [
    "Message not signed",
    "Message not encrypted"
  ]
}
```

**Procesar todos los perfiles:**
```bash
# PEPPOL
curl -X POST http://localhost:5000/api/as4/native/process \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/PEPPOL-UserMessage-Simple.xml | jq .

# Generic
curl -X POST http://localhost:5000/api/as4/native/process \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/Generic-UserMessage-Simple.xml | jq .
```

---

### **Paso 6: Generate Receipt - Generar Acuse Manualmente**

Genera un AS4 Receipt para un mensaje específico.

```bash
curl -X POST "http://localhost:5000/api/as4/native/generate-receipt?messageId=msg-edelivery-001@example.com" \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "receiptMessageId": "receipt-xyz789@server.local",
  "refToMessageId": "msg-edelivery-001@example.com",
  "timestamp": "2025-11-13T12:10:00Z",
  "receiptXml": "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<soap:Envelope xmlns:soap=\"http://www.w3.org/2003/05/soap-envelope\" ...>\n  <soap:Header>\n    <eb:Messaging ...>\n      <eb:SignalMessage>\n        <eb:MessageInfo>\n          <eb:Timestamp>2025-11-13T12:10:00Z</eb:Timestamp>\n          <eb:MessageId>receipt-xyz789@server.local</eb:MessageId>\n          <eb:RefToMessageId>msg-edelivery-001@example.com</eb:RefToMessageId>\n        </eb:MessageInfo>\n        <eb:Receipt>\n          ...\n        </eb:Receipt>\n      </eb:SignalMessage>\n    </eb:Messaging>\n  </soap:Header>\n  <soap:Body/>\n</soap:Envelope>"
}
```

**Guardar el Receipt XML:**
```bash
curl -X POST "http://localhost:5000/api/as4/native/generate-receipt?messageId=msg-edelivery-001@example.com" \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml \
  | jq -r '.receiptXml' > generated-receipt.xml

# Ver el XML generado
cat generated-receipt.xml
```

---

### **Paso 7: Storage - Consultar Mensajes Almacenados**

#### 7.1 Estadísticas
```bash
curl "http://localhost:5000/api/as4/native/storage/stats?fromDate=2025-11-13T00:00:00Z&toDate=2025-11-13T23:59:59Z" | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "stats": {
    "totalMessages": 3,
    "successfulMessages": 3,
    "failedMessages": 0,
    "retryingMessages": 0,
    "messagesByType": {
      "UserMessage": 3,
      "SignalMessage": 0
    },
    "messagesByStatus": {
      "Processed": 3,
      "Draft": 0,
      "Sent": 0,
      "Error": 0
    },
    "periodStart": "2025-11-13T00:00:00Z",
    "periodEnd": "2025-11-13T23:59:59Z",
    "averageProcessingTimeMs": 45.2
  }
}
```

#### 7.2 Buscar Mensajes
```bash
curl -X POST http://localhost:5000/api/as4/native/storage/search \
  -H "Content-Type: application/json" \
  -d '{
    "fromDate": "2025-11-13T00:00:00Z",
    "maxResults": 10
  }' | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "totalCount": 3,
  "results": [
    {
      "messageId": "msg-edelivery-001@example.com",
      "messageType": "UserMessage",
      "timestamp": "2025-11-13T10:00:00Z",
      "fromPartyId": "urn:edelivery:sender:ES12345",
      "toPartyId": "urn:edelivery:receiver:ES67890",
      "service": "urn:edelivery:services:invoice",
      "action": "SubmitInvoice",
      "status": "Processed"
    },
    {
      "messageId": "peppol-msg-001@example.com",
      "messageType": "UserMessage",
      "timestamp": "2025-11-13T10:05:00Z",
      "fromPartyId": "9944:es123456789",
      "toPartyId": "9944:es987654321",
      "service": "busdox-docid-qns::urn:oasis:names...",
      "status": "Processed"
    }
  ]
}
```

#### 7.3 Obtener Mensaje Específico
```bash
curl http://localhost:5000/api/as4/native/storage/message/msg-edelivery-001@example.com | jq .
```

#### 7.4 Historial de Transiciones
```bash
curl http://localhost:5000/api/as4/native/storage/message/msg-edelivery-001@example.com/history | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "messageId": "msg-edelivery-001@example.com",
  "transitionCount": 3,
  "transitions": [
    {
      "from": "Draft",
      "to": "Received",
      "timestamp": "2025-11-13T12:05:00Z",
      "reason": "Message received for processing"
    },
    {
      "from": "Received",
      "to": "Processing",
      "timestamp": "2025-11-13T12:05:00.100Z",
      "reason": "Started processing"
    },
    {
      "from": "Processing",
      "to": "Processed",
      "timestamp": "2025-11-13T12:05:00.150Z",
      "reason": "Processing completed successfully"
    }
  ]
}
```

---

### **Paso 8: Certificados y Seguridad**

#### 8.1 Listar Certificados Disponibles
```bash
curl http://localhost:5000/api/as4/native/certificates | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "certificates": [
    {
      "thumbprint": "ABC123...",
      "subject": "CN=Test Certificate, O=Example Corp",
      "issuer": "CN=Test CA",
      "validFrom": "2025-01-01T00:00:00Z",
      "validTo": "2026-01-01T00:00:00Z",
      "daysUntilExpiration": 49,
      "hasPrivateKey": true,
      "isExpiringSoon": false
    }
  ]
}
```

#### 8.2 Validar Certificado
```bash
curl "http://localhost:5000/api/as4/native/certificates/ABC123.../validate" | jq .
```

#### 8.3 Algoritmos de Firma Soportados
```bash
curl http://localhost:5000/api/as4/native/security/signature/algorithms | jq .
```

**Respuesta esperada:**
```json
{
  "success": true,
  "algorithms": [
    {
      "name": "RSA-SHA256",
      "uri": "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256",
      "isDefault": true,
      "isRecommended": true
    },
    {
      "name": "RSA-SHA512",
      "uri": "http://www.w3.org/2001/04/xmldsig-more#rsa-sha512",
      "isRecommended": true
    }
  ]
}
```

#### 8.4 Algoritmos de Cifrado Soportados
```bash
curl http://localhost:5000/api/as4/native/security/encryption/algorithms | jq .
```

---

## 🎬 Script de Demo Completo

Guarda este script como `demo-native.sh`:

```bash
#!/bin/bash

API_URL="http://localhost:5000"
SAMPLES="./SampleMessages"

echo "=== AS4 Native Processing Demo ==="
echo ""

echo "1. Health Check..."
curl -s $API_URL/api/as4/native/health | jq .
echo ""

echo "2. Parse eDelivery Message..."
curl -s -X POST $API_URL/api/as4/native/parse \
  -H "Content-Type: application/soap+xml" \
  --data-binary @$SAMPLES/eDelivery-UserMessage-Simple.xml | jq .
echo ""

echo "3. Validate Structure..."
curl -s -X POST $API_URL/api/as4/native/validate-structure \
  -H "Content-Type: application/soap+xml" \
  --data-binary @$SAMPLES/eDelivery-UserMessage-Simple.xml | jq .
echo ""

echo "4. Validate eDelivery Profile..."
curl -s -X POST "$API_URL/api/as4/native/validate-profile?profile=eDelivery" \
  -H "Content-Type: application/soap+xml" \
  --data-binary @$SAMPLES/eDelivery-UserMessage-Simple.xml | jq .
echo ""

echo "5. Process Message (Full Flow)..."
curl -s -X POST $API_URL/api/as4/native/process \
  -H "Content-Type: application/soap+xml" \
  --data-binary @$SAMPLES/eDelivery-UserMessage-Simple.xml | jq .
echo ""

echo "6. Get Storage Stats..."
curl -s "$API_URL/api/as4/native/storage/stats?fromDate=2025-11-13T00:00:00Z" | jq .
echo ""

echo "7. Search Messages..."
curl -s -X POST $API_URL/api/as4/native/storage/search \
  -H "Content-Type: application/json" \
  -d '{"maxResults": 10}' | jq .
echo ""

echo "8. Get Message Details..."
curl -s $API_URL/api/as4/native/storage/message/msg-edelivery-001@example.com | jq .
echo ""

echo "9. Get Message History..."
curl -s $API_URL/api/as4/native/storage/message/msg-edelivery-001@example.com/history | jq .
echo ""

echo "=== Demo Complete ==="
```

Ejecuta:
```bash
chmod +x demo-native.sh
./demo-native.sh
```

---

## 📊 Tabla de Endpoints

| Método | Endpoint | Propósito | Demo Priority |
|--------|----------|-----------|---------------|
| POST | /process | Flujo completo | ⭐⭐⭐ HIGH |
| POST | /parse | Solo parseo | ⭐⭐⭐ HIGH |
| POST | /validate-profile | Validar perfil | ⭐⭐⭐ HIGH |
| POST | /validate-structure | Validar XML | ⭐⭐ MEDIUM |
| POST | /generate-receipt | Generar receipt | ⭐⭐ MEDIUM |
| GET | /storage/stats | Estadísticas | ⭐⭐ MEDIUM |
| POST | /storage/search | Buscar mensajes | ⭐⭐ MEDIUM |
| GET | /storage/message/{id} | Detalles mensaje | ⭐ LOW |
| GET | /storage/message/{id}/history | Historial | ⭐ LOW |
| GET | /health | Estado sistema | ⭐ LOW |
| GET | /certificates | Listar certs | ⭐ LOW |
| GET | /security/.../algorithms | Algoritmos | ⭐ LOW |

---

## 💡 Puntos Clave para la Demo

1. **Parse** muestra la extracción de información sin procesamiento
2. **Validate** demuestra las reglas de cada perfil
3. **Process** es el flujo completo end-to-end
4. **Generate Receipt** muestra la generación de respuestas AS4
5. **Storage** demuestra trazabilidad y auditoría
6. Los **warnings** sobre seguridad indican funcionalidad futura (firma/cifrado)

¡Listo para demostrar! 🚀
