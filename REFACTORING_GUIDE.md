# 🔄 Guía de Refactorización de Estructura - Estado Actual

## ✅ Completado

### Fase 1: Limpieza de Emojis
- ✅ Eliminados todos los emojis de comentarios en código C#
- ✅ AS4MessageRepository.cs y AS4StateManager.cs actualizados

### Fase 2: Estructura de Carpetas
- ✅ Creadas todas las carpetas nuevas:
  - `Core/Contracts/Messaging/`
  - `Core/Contracts/Security/`
  - `Core/Contracts/Profiles/`
  - `Core/Contracts/Storage/`
  - `Core/Contracts/Transport/`
  - `Core/Models/` y `Core/Models/Enums/`
  - `Features/NativeProcessing/` con subcarpetas
  - `Features/ProxyMode/` con subcarpetas
  - `Configuration/DependencyInjection/`
  - `Configuration/Settings/`

### Fase 3: Movimiento de Archivos
- ✅ Interfaces movidas a `Core/Contracts/`
- ✅ Implementaciones movidas a `Features/`
- ✅ Configuración reorganizada

---

## ⚠️ Pendiente (Completar con Visual Studio)

### 📝 Paso 1: Actualizar Namespaces Automáticamente

**Usar la funcionalidad "Refactor > Rename" de Visual Studio para actualizar namespaces:**

1. Abrir Visual Studio 2022
2. Para cada archivo movido, hacer clic derecho en el `namespace` declarado
3. Seleccionar **"Refactor" > "Sync with Folder Structure"** o **"Rename"**
4. VS actualizará automáticamente todos los `using` statements

#### Archivos que Necesitan Actualización de Namespace:

**Core/Contracts/Security/**
- `IAS4CertificateManager.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Security`
- `IAS4SignatureHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Security`
- `IAS4EncryptionHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Security`

**Core/Contracts/Storage/**
- `IAS4MessageRepository.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Storage`
- `IAS4StateManager.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Storage`

**Core/Contracts/Messaging/**
- `IAS4MessageProcessor.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Messaging`

**Core/Contracts/Profiles/**
- `IAS4ProfileHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Profiles`

**Core/Contracts/Transport/**
- `IAS4ProxyService.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Transport`

**Features/NativeProcessing/Parsing/**
- `AS4MessageParser.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Parsing`

**Features/NativeProcessing/Processing/**
- `AS4MessageProcessor.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Processing`

**Features/NativeProcessing/Profiles/**
- `PeppolProfileHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Profiles`
- `eDeliveryProfileHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Profiles`
- `GenericAS4ProfileHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Profiles`

**Features/NativeProcessing/Security/**
- `Certificates/AS4CertificateManager.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security.Certificates`
- `Encryption/AS4EncryptionHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security.Encryption`
- `Signing/AS4SignatureHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security.Signing`
- `AS4SecurityHandler.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security`

**Features/NativeProcessing/Storage/InMemory/**
- `AS4MessageRepository.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Storage.InMemory`
- `AS4StateManager.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Storage.InMemory`

**Features/ProxyMode/**
- `AS4ProxyService.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.ProxyMode`
- `Clients/AS4HttpClientService.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.ProxyMode.Clients`

**Configuration/DependencyInjection/**
- `AS4NativeServiceRegistration.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection`
- `AS4ServiceRegistration.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection`

**Configuration/Settings/**
- `AS4Settings.cs` → `namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings`

---

### 📝 Paso 2: Separar Modelos (Opcional pero Recomendado)

**Dividir `Models/AS4NativeModels.cs` en:**

```
Core/Models/
├── AS4Message.cs
├── AS4PartyInfo.cs
├── AS4CollaborationInfo.cs
├── AS4PayloadInfo.cs
├── AS4SecurityInfo.cs
├── AS4ProcessingResult.cs
├── AS4Receipt.cs
└── Enums/
    └── AS4MessageType.cs
```

**Namespace para todos:** `POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Models`

**Dividir `Models/AS4ProxyModels.cs` en:**

```
Core/Models/
├── AS4ProxyRequest.cs
├── AS4ProxyResponse.cs
└── AS4ProxyResult.cs
```

---

### 📝 Paso 3: Actualizar Referencias en Configuration

**Archivo:** `Configuration/DependencyInjection/AS4NativeServiceRegistration.cs`

Actualizar los `using` statements al inicio:

```csharp
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Messaging;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Security;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Storage;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Profiles;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Parsing;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Processing;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Profiles;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security.Certificates;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security.Signing;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Security.Encryption;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Features.NativeProcessing.Storage.InMemory;
```

---

### 📝 Paso 4: Actualizar Controllers

**Archivo:** `POC.AS4.Protocol.API/Controllers/AS4NativeController.cs`

Actualizar usings:

```csharp
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Messaging;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Security;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Profiles;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Models;
```

**Archivo:** `POC.AS4.Protocol.API/Controllers/AS4ProxyController.cs`

Actualizar usings:

```csharp
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Contracts.Transport;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core.Models;
```

---

### 📝 Paso 5: Compilar y Verificar

```bash
cd "c:\Desarrollo\GS-FR\Repositorio\resources\POC.AS4.Protocol.Demo"
dotnet build
```

Si hay errores, Visual Studio mostrará los archivos que necesitan ajustes adicionales.

---

## 🔧 Alternativa Rápida con Visual Studio

**Si prefieres que Visual Studio haga todo automáticamente:**

1. Abrir solución en VS 2022
2. Clic derecho en carpeta `POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4`
3. Seleccionar **"Sync Namespaces"** (si está disponible en VS 2022)
4. O usar extensión **ReSharper** con "Adjust Namespaces"

---

## 📚 Nueva Estructura Final (Objetivo)

```
POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4/
├── Configuration/
│   ├── DependencyInjection/
│   │   ├── AS4NativeServiceRegistration.cs
│   │   └── AS4ServiceRegistration.cs
│   └── Settings/
│       └── AS4Settings.cs
│
├── Core/
│   ├── Contracts/
│   │   ├── Messaging/
│   │   │   └── IAS4MessageProcessor.cs
│   │   ├── Security/
│   │   │   ├── IAS4CertificateManager.cs
│   │   │   ├── IAS4SignatureHandler.cs
│   │   │   └── IAS4EncryptionHandler.cs
│   │   ├── Profiles/
│   │   │   └── IAS4ProfileHandler.cs
│   │   ├── Storage/
│   │   │   ├── IAS4MessageRepository.cs
│   │   │   └── IAS4StateManager.cs
│   │   └── Transport/
│   │       └── IAS4ProxyService.cs
│   │
│   └── Models/
│       ├── AS4Message.cs
│       ├── AS4PartyInfo.cs
│       ├── AS4CollaborationInfo.cs
│       ├── AS4PayloadInfo.cs
│       ├── AS4SecurityInfo.cs
│       ├── AS4ProcessingResult.cs
│       ├── AS4Receipt.cs
│       ├── AS4ProxyRequest.cs
│       ├── AS4ProxyResponse.cs
│       └── Enums/
│           └── AS4MessageType.cs
│
├── Features/
│   ├── NativeProcessing/
│   │   ├── Parsing/
│   │   │   └── AS4MessageParser.cs
│   │   ├── Processing/
│   │   │   └── AS4MessageProcessor.cs
│   │   ├── Profiles/
│   │   │   ├── PeppolProfileHandler.cs
│   │   │   ├── eDeliveryProfileHandler.cs
│   │   │   └── GenericAS4ProfileHandler.cs
│   │   ├── Security/
│   │   │   ├── Certificates/
│   │   │   │   └── AS4CertificateManager.cs
│   │   │   ├── Encryption/
│   │   │   │   └── AS4EncryptionHandler.cs
│   │   │   ├── Signing/
│   │   │   │   └── AS4SignatureHandler.cs
│   │   │   └── AS4SecurityHandler.cs
│   │   └── Storage/
│   │       └── InMemory/
│   │           ├── AS4MessageRepository.cs
│   │           └── AS4StateManager.cs
│   │
│   └── ProxyMode/
│       ├── AS4ProxyService.cs
│       └── Clients/
│           └── AS4HttpClientService.cs
│
└── README.md
```

---

## ⏱️ Tiempo Estimado

- **Con Visual Studio Refactoring Tools:** ~10-15 minutos
- **Con ReSharper:** ~5 minutos
- **Manual:** ~45 minutos

---

## 🎯 Beneficios Una Vez Completado

✅ Estructura clara por responsabilidad
✅ Fácil navegación y mantenimiento
✅ Separación limpia de contratos e implementaciones
✅ Preparado para testing unitario por feature
✅ Escalable para nuevos módulos

---

## 📞 Si Necesitas Ayuda

Si encuentras problemas durante la refactorización:
1. Compartir el error de compilación específico
2. Puedo ayudarte a ajustar archivos individuales
3. O podemos revertir y hacer cambios más incrementales

