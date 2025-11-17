# POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4

## 📋 Descripción

Capa de **Infrastructure** del proyecto POC AS4 Protocol, implementada siguiendo **Vertical Slices Architecture** con Bounded Contexts claramente separados.

Esta biblioteca contiene toda la infraestructura técnica para:
- ✅ Procesamiento nativo de mensajes AS4 (PEPPOL, eDelivery)
- ✅ Proxy/Gateway para reenvío de mensajes AS4
- ✅ Seguridad (firmas digitales, cifrado, certificados)
- ✅ Almacenamiento temporal (mock en memoria)

## 🏗️ Arquitectura: Vertical Slices

El proyecto sigue **Vertical Slices Architecture**, organizando el código por **Bounded Contexts** en lugar de capas técnicas:

```
POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4/
│
├── NativeProcessing/              # ⭐ Bounded Context: Procesamiento AS4 Nativo
│   ├── Contracts/                 # Interfaces (IAS4MessageParser, IAS4MessageProcessor, etc.)
│   ├── Models/                    # Modelos específicos de NativeProcessing
│   │   ├── Enums/                 # AS4MessageType, MessageStatus, CertificateRevocationStatus
│   │   ├── AS4Message.cs
│   │   ├── AS4Receipt.cs
│   │   ├── AS4ProcessingResult.cs
│   │   ├── AS4ValidationResult.cs
│   │   ├── AS4StoredMessage.cs
│   │   ├── AS4SecurityConfig.cs
│   │   └── ... (20 archivos)
│   ├── Parsing/                   # Parsers SOAP/AS4
│   ├── Processing/                # Procesadores de mensajes
│   ├── Profiles/                  # Handlers de perfiles (PEPPOL, eDelivery, Generic)
│   ├── Security/                  # Firma, cifrado, certificados
│   └── Storage/                   # Repositorios
│       └── InMemory/              # Implementación mock (ver README)
│
├── ProxyMode/                     # ⭐ Bounded Context: Proxy/Gateway AS4
│   ├── Contracts/                 # IAS4ProxyService
│   ├── Models/                    # AS4ProxyRequest, AS4ProxyResponse, AS4SendRequest, etc.
│   ├── Http/                      # Cliente HTTP para reenvío
│   └── AS4ProxyService.cs         # Servicio principal
│
├── SharedKernel/                  # ⭐ Componentes compartidos entre BC
│   ├── Models/                    # AS4PartyInfo, AS4CollaborationInfo, AS4PayloadInfo, AS4SecurityInfo
│   │   └── Enums/                 # SignatureAlgorithm, EncryptionAlgorithm, KeyWrapAlgorithm
│   ├── Exceptions/                # (reservado para excepciones compartidas)
│   └── Utilities/                 # (reservado para utilidades compartidas)
│
└── Configuration/                 # ⭐ Configuración y Dependency Injection
    ├── Settings/                  # AS4Settings (configuración centralizada)
    └── DependencyInjection/       # Módulos DI por Bounded Context
        ├── NativeProcessingModule.cs
        ├── ProxyModeModule.cs
        └── AS4InfrastructureExtensions.cs
```

## 🎯 Bounded Contexts

### 1. NativeProcessing (Procesamiento Nativo AS4)
**Responsabilidad:** Procesar mensajes AS4 de forma nativa según perfiles estándar.

**Casos de uso:**
- Recibir mensaje AS4 → Parsear → Validar → Procesar → Generar Receipt
- Firmar y cifrar payloads según perfil (PEPPOL/eDelivery)
- Validar firmas digitales y certificados
- Gestionar estados de mensajes (Received → Processing → Processed)

**Perfiles soportados:**
- **PEPPOL** (Pan-European Public Procurement Online)
- **eDelivery** (European Commission)
- **Generic AS4** (RFC 5990/RFC 5991)

### 2. ProxyMode (Proxy/Gateway AS4)
**Responsabilidad:** Actuar como gateway transparente entre sistemas AS4.

**Casos de uso:**
- Reenviar mensaje AS4 sin procesamiento interno
- Extraer información básica (MessageId, PartyIds)
- Health check del gateway remoto
- Transformación mínima de requests

**Escenarios:**
- Sistema legacy → Proxy → Access Point AS4 externo
- Multi-tenancy: enrutamiento por PartyId

### 3. SharedKernel (Núcleo Compartido)
**Responsabilidad:** Modelos y lógica compartida entre bounded contexts.

**Contenido:**
- Modelos de dominio comunes (AS4PartyInfo, AS4CollaborationInfo)
- Enums de algoritmos criptográficos
- Value Objects reutilizables

## 🚀 Uso

### Registro en Dependency Injection

**Opción 1: Registrar ambos Bounded Contexts**
```csharp
// Program.cs
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection;

builder.Services.AddAS4Infrastructure(builder.Configuration);
```

**Opción 2: Registrar solo NativeProcessing**
```csharp
builder.Services.AddAS4NativeProcessing(builder.Configuration);
```

**Opción 3: Registrar solo ProxyMode**
```csharp
builder.Services.AddAS4ProxyMode(builder.Configuration);
```

### Configuración (appsettings.json)

```json
{
  "AS4": {
    "Proxy": {
      "SendUrl": "https://external-ap.example.com/as4/send",
      "ReceiveUrl": "https://external-ap.example.com/as4/receive",
      "SenderAP": "urn:oasis:names:tc:ebcore:partyid-type:iso6523:9999:000001",
      "ReceiverAP": "urn:oasis:names:tc:ebcore:partyid-type:iso6523:9999:000002"
    },
    "Transport": {
      "TimeoutMinutes": 2,
      "MaxRetries": 3,
      "ValidateSSL": false
    },
    "Security": {
      "ValidateCertificates": true,
      "SignMessages": true,
      "EncryptPayloads": false,
      "SigningCertificateThumbprint": "ABC123..."
    }
  }
}
```

### Ejemplo: Procesar Mensaje AS4 (NativeProcessing)

```csharp
[ApiController]
[Route("api/as4/native")]
public class AS4NativeController : ControllerBase
{
    private readonly IAS4MessageProcessor _processor;
    private readonly IAS4MessageParser _parser;

    public AS4NativeController(
        IAS4MessageProcessor processor,
        IAS4MessageParser parser)
    {
        _processor = processor;
        _parser = parser;
    }

    [HttpPost("receive")]
    public async Task<IActionResult> ReceiveMessage()
    {
        // 1. Leer contenido raw
        var rawContent = await ReadRawContentAsync();
        
        // 2. Parsear mensaje AS4
        var message = await _parser.ParseAsync(
            rawContent, 
            Request.ContentType);
        
        // 3. Procesar según perfil
        var result = await _processor.ProcessAsync(message);
        
        // 4. Devolver Receipt
        if (result.IsSuccess && result.GeneratedReceipt != null)
        {
            return Ok(result.GeneratedReceipt);
        }
        
        return BadRequest(result.ErrorMessage);
    }
}
```

### Ejemplo: Reenviar Mensaje (ProxyMode)

```csharp
[ApiController]
[Route("api/as4/proxy")]
public class AS4ProxyController : ControllerBase
{
    private readonly IAS4ProxyService _proxyService;

    public AS4ProxyController(IAS4ProxyService proxyService)
    {
        _proxyService = proxyService;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendMessage([FromBody] AS4ProxyRequest request)
    {
        var response = await _proxyService.SendAsync(request);
        
        return response.Success 
            ? Ok(response) 
            : StatusCode(response.StatusCode, response);
    }
}
```

## 📦 Dependencias

- **Microsoft.Extensions.DependencyInjection** - Dependency Injection
- **Microsoft.Extensions.Configuration** - Configuración
- **Microsoft.Extensions.Logging** - Logging
- **System.Security.Cryptography** - Firmas y cifrado
- **System.Security.Cryptography.X509Certificates** - Certificados digitales

## ⚠️ Limitaciones Actuales (POC)

### Storage (InMemory)
- ❌ **NO usar en producción** - Los datos se pierden al reiniciar
- ❌ No escalable horizontalmente
- ✅ Solo para desarrollo/testing

👉 Ver [`NativeProcessing/Storage/InMemory/README.md`](./NativeProcessing/Storage/InMemory/README.md) para guía de migración a producción.

### Seguridad
- ⚠️ Certificados mock para desarrollo
- ⚠️ Validación SSL deshabilitada por defecto
- 🔒 En producción: usar certificados reales y habilitar validación

### Perfiles AS4
- ✅ PEPPOL: Implementación completa
- ✅ eDelivery: Implementación completa
- ⚠️ Generic: Implementación básica (sin validaciones estrictas)

## 🧪 Testing

```bash
# Ejecutar tests del proyecto INFRA
dotnet test POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Tests

# Tests de integración con mock repositories
dotnet test --filter Category=Integration
```

## 📚 Documentación Adicional

- **Guía de Implementación:** [`docs/guides/IMPLEMENTATION_GUIDE.md`](../../docs/guides/IMPLEMENTATION_GUIDE.md)
- **Quick Start:** [`docs/guides/QUICKSTART.md`](../../docs/guides/QUICKSTART.md)
- **Arquitectura AS4:** [`docs/architecture/ARCHITECTURE-AS4.md`](../../docs/architecture/ARCHITECTURE-AS4.md)
- **Comparación de Perfiles:** [`docs/architecture/PROFILES_COMPARISON.md`](../../docs/architecture/PROFILES_COMPARISON.md)

## 🤝 Contribución

Este es un proyecto POC para demostración. Para contribuir:
1. Seguir Vertical Slices Architecture
2. Mantener separación clara de Bounded Contexts
3. Actualizar READMEs al agregar nuevas funcionalidades
4. Documentar decisiones arquitectónicas en `/docs`

## 📝 Changelog

Ver [`docs/changelog/CHANGELOG_FASE2.md`](../../docs/changelog/CHANGELOG_FASE2.md) para historial de cambios detallado.

---

**Arquitectura:** Vertical Slices + Bounded Contexts (DDD)  
**Versión:** POC 1.0  
**Framework:** .NET 8.0  
**Última actualización:** Noviembre 2025
