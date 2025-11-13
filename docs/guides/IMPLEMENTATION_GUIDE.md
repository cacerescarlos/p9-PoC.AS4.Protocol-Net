# 🚀 AS4 Protocol Demo - Guía de Implementación Completa

## 📋 Resumen de la Arquitectura

Este proyecto implementa un **Gateway AS4** con dos modos de operación:

### ✅ **Fase 1: Proxy Mode (COMPLETO)**
- Reenvío transparente de mensajes AS4
- Cliente HTTP optimizado con retries y circuit breaker
- Health checks y monitoreo básico

### ✅ **Fase 2: Native Processing (IMPLEMENTADO)**
- Parseo completo de mensajes AS4
- Validación de perfiles (PEPPOL implementado)
- Manejo de seguridad WS-Security (básico)
- Generación de AS4 Receipts

---

## 🏗️ Estructura del Proyecto

```
POC.AS4.Protocol.Demo/
├── POC.AS4.Protocol.API/
│   ├── Controllers/
│   │   ├── AS4ProxyController.cs      ✅ Endpoints Proxy (NO MODIFICADO)
│   │   └── AS4NativeController.cs     ⭐ Endpoints Native (NUEVO)
│   ├── Program.cs                     ✅ Configuración DI
│   └── appsettings.json              ✅ Configuración
│
└── POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4/
    ├── Configuration/
    │   ├── AS4ServiceRegistration.cs         ✅ DI Proxy
    │   ├── AS4NativeServiceRegistration.cs   ✅ DI Native
    │   └── AS4Settings.cs                    ✅ Settings
    │
    ├── Core/                           ⭐ Interfaces
    │   ├── IAS4MessageProcessor.cs
    │   ├── IAS4ProfileHandler.cs       ⭐ NUEVO
    │   └── IAS4ProxyService.cs
    │
    ├── Models/
    │   ├── AS4NativeModels.cs          ✅ Modelos completos
    │   └── AS4ProxyModels.cs
    │
    ├── Native/                         ⭐ Procesamiento Nativo
    │   ├── Parsing/
    │   │   └── AS4MessageParser.cs     ✅ Parser AS4
    │   ├── Processing/
    │   │   └── AS4MessageProcessor.cs  ✅ Processor principal
    │   ├── Profiles/
    │   │   └── PeppolProfileHandler.cs ⭐ NUEVO - Perfil PEPPOL
    │   ├── Security/
    │   │   └── AS4SecurityHandler.cs   ✅ WS-Security básico
    │   └── Storage/
    │       └── AS4MessageRepository.cs ⏸️ Pendiente
    │
    ├── Proxy/                          ✅ Proxy Mode
    │   └── AS4ProxyService.cs
    │
    └── Transport/
        └── AS4HttpClientService.cs     ✅ Cliente HTTP
```

---

## 🎯 Endpoints Disponibles

### **1️⃣ Proxy Endpoints (AS4ProxyController)** - ✅ FUNCIONANDO

#### `POST /api/v1/as4/send`
Envía un mensaje AS4 a través del proxy.

#### `POST /api/v1/as4/receive`
Recibe un mensaje AS4 desde el servidor remoto.

#### `POST /api/v1/as4/extract`
**⭐ IMPORTANTE - NO MODIFICADO**  
Extrae el contenido XML de un mensaje AS4.

#### `GET /api/v1/as4/health`
Health check del proxy.

---

### **2️⃣ Native Endpoints (AS4NativeController)** - ⭐ NUEVO

#### `POST /api/v1/as4/native/process`
**Procesamiento completo de mensaje AS4**
- Parsea el mensaje
- Valida estructura
- Valida seguridad
- Identifica perfil (PEPPOL)
- Genera receipt

**Ejemplo de respuesta:**
```json
{
  "success": true,
  "messageId": "uuid@hostname",
  "messageType": "UserMessage",
  "from": {
    "partyId": "iso6523-actorid-upis::9915:test",
    "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator"
  },
  "to": {
    "partyId": "iso6523-actorid-upis::9915:prod",
    "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder"
  },
  "collaboration": {
    "service": "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0",
    "action": "Submit",
    "conversationId": "conv-123"
  },
  "payloadCount": 1,
  "security": {
    "isSigned": true,
    "isEncrypted": false
  },
  "receipt": {
    "messageId": "receipt-uuid@hostname",
    "refToMessageId": "uuid@hostname",
    "timestamp": "2025-11-11T10:00:00Z",
    "isNonRepudiation": true
  }
}
```

---

#### `POST /api/v1/as4/native/parse`
**Solo parsea el mensaje sin validaciones**
- Extrae toda la información del mensaje
- No valida perfiles
- No valida seguridad

---

#### `POST /api/v1/as4/native/validate-profile`
**Valida contra perfil PEPPOL**

**Ejemplo de respuesta:**
```json
{
  "success": true,
  "profileFound": true,
  "profileName": "PEPPOL",
  "profileVersion": "2.0",
  "validation": {
    "isValid": true,
    "errors": [],
    "warnings": [
      "Service 'custom-service' is not a standard PEPPOL ProcessId"
    ]
  },
  "messageInfo": {
    "messageId": "uuid@hostname",
    "from": "iso6523-actorid-upis::9915:test",
    "to": "iso6523-actorid-upis::9915:prod",
    "service": "custom-service",
    "action": "Submit"
  }
}
```

**Validaciones PEPPOL implementadas:**
- ✅ Party IDs en formato `scheme::identifier`
- ✅ ProcessIds conocidos de PEPPOL
- ✅ Document Types UBL
- ✅ Propiedades requeridas: `originalSender`, `finalRecipient`
- ✅ Signature obligatorio
- ✅ Roles válidos según ebMS3

---

#### `POST /api/v1/as4/native/generate-receipt`
**Genera AS4 Receipt para un mensaje**

---

#### `POST /api/v1/as4/native/validate-structure`
**Valida estructura básica AS4 (sin perfil)**

---

#### `GET /api/v1/as4/native/health`
**Health check del procesamiento nativo**

---

## ⚙️ Configuración

### appsettings.json

```json
{
  "AS4": {
    "Proxy": {
      "SendUrl": "http://192.168.2.101:8888/ap",
      "ReceiveUrl": "http://192.168.2.101:8888/ap",
      "ExtractorUrl": "http://192.168.2.101:8888/ap/extractor",
      "SenderAP": "GS_FR_AP_TEST",
      "ReceiverAP": "GS_FR_AP_PROD",
      "AuthToken": "NjIh9tIx3Rgzme19mGIy"
    },
    "Transport": {
      "TimeoutMinutes": 5,
      "MaxRetries": 1,
      "RetryDelayMs": 500,
      "ValidateSSL": false,
      "UseProxy": false
    },
    "Security": {
      "ValidateCertificates": false,
      "DefaultCertificatePath": null,
      "DefaultCertificatePassword": null
    }
  }
}
```

---

## 🧪 Cómo Probar

### 1️⃣ Probar Proxy Mode (Endpoints Originales)

```bash
# Health check proxy
curl -X GET http://localhost:5000/api/v1/as4/health

# Extract (NO MODIFICADO - SIGUE FUNCIONANDO)
curl -X POST http://localhost:5000/api/v1/as4/extract \
  -H "Content-Type: multipart/related" \
  --data-binary @mensaje.as4
```

---

### 2️⃣ Probar Native Processing

```bash
# Health check native
curl -X GET http://localhost:5000/api/v1/as4/native/health

# Parse mensaje
curl -X POST http://localhost:5000/api/v1/as4/native/parse \
  -H "Content-Type: multipart/related" \
  --data-binary @mensaje.as4

# Procesar mensaje completo
curl -X POST http://localhost:5000/api/v1/as4/native/process \
  -H "Content-Type: multipart/related" \
  --data-binary @mensaje.as4

# Validar perfil PEPPOL
curl -X POST http://localhost:5000/api/v1/as4/native/validate-profile \
  -H "Content-Type: multipart/related" \
  --data-binary @mensaje-peppol.as4
```

---

## 📊 Perfil PEPPOL Implementado

### ✅ Características Soportadas

1. **Party IDs**
   - Formato: `scheme::identifier`
   - Schemes: `iso6523-actorid-upis`, `ean`, `gln`, `duns`, `ovt`, etc.
   - Ejemplo: `iso6523-actorid-upis::9915:test`

2. **Process IDs conocidos**
   - BIS Billing 3.0: `urn:fdc:peppol.eu:2017:poacc:billing:01:1.0`
   - BIS Ordering 3.0: `urn:fdc:peppol.eu:poacc:bis:ordering:3`
   - BIS Despatch Advice 3.0
   - BIS Catalogue 3.0

3. **Document Types UBL**
   - Invoice, CreditNote, Order, DespatchAdvice, etc.

4. **Seguridad**
   - Signature obligatorio (RSA-SHA256)
   - Encryption opcional
   - Timestamp con tolerancia 5 minutos

5. **Propiedades Requeridas**
   - `originalSender`
   - `finalRecipient`
   - `compressionType` (agregado automáticamente)

---

## 🔄 Próximos Pasos (Fase 3)

### ⏸️ Pendientes de Implementación

1. **AS4MessageRepository** (Storage)
   - Persistencia de mensajes
   - Historial de transacciones
   - Búsqueda y consultas

2. **WS-Security Completo**
   - Firma XML-DSIG real
   - Encriptación
   - Validación de certificados

3. **Más Perfiles**
   - GenericAS4ProfileHandler
   - eDeliveryProfileHandler
   - Custom profiles

4. **Enterprise Features**
   - Observabilidad completa (Metrics, Tracing)
   - High availability
   - Message retry & dead letter queue

---

## 📝 Notas Importantes

### ✅ LO QUE NO SE MODIFICÓ
- ✅ `AS4ProxyController` - Todos los endpoints proxy siguen igual
- ✅ Endpoint `/extract` - **Sigue funcionando exactamente igual**
- ✅ `AS4ProxyService` - Sin cambios
- ✅ `AS4HttpClientService` - Sin cambios

### ⭐ LO QUE SE AGREGÓ
- ⭐ `AS4NativeController` - **Nuevo controlador separado**
- ⭐ `IAS4ProfileHandler` - **Nueva interfaz**
- ⭐ `PeppolProfileHandler` - **Implementación PEPPOL completa**
- ⭐ `AS4NativeServiceRegistration` - **DI para native processing**
- ⭐ Nuevos endpoints bajo `/api/v1/as4/native/*`

---

## 🎓 Referencias

- [OASIS AS4 Profile](http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/)
- [PEPPOL AS4 Profile v2.0](https://docs.peppol.eu/edelivery/as4/)
- [ebMS3 Core Specification](http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/core/)
- [PEPPOL Technical Specifications](https://peppol.org/)

---

## 💡 Uso Recomendado

1. **Para Proxy simple**: Usa los endpoints originales en `AS4ProxyController`
2. **Para procesamiento completo**: Usa `AS4NativeController`
3. **Para validación PEPPOL**: Usa `/native/validate-profile`
4. **Para debugging**: Usa `/native/parse` para ver estructura del mensaje

---

¡Proyecto listo para Fase 2! 🚀
