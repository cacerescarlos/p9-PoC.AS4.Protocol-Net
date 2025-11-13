# 📋 Comparativa de Perfiles AS4

## Resumen Ejecutivo

Este documento explica las diferencias entre los **tres perfiles AS4** implementados en el proyecto, sus casos de uso, requisitos técnicos y referencias oficiales.

---

## 🎯 Los Tres Perfiles Implementados

### 1. **PEPPOL AS4** (`PeppolProfileHandler.cs`)
**Para comercio electrónico europeo (facturas, órdenes, albaranes)**

### 2. **eDelivery CEF** (`eDeliveryProfileHandler.cs`)
**Para servicios públicos europeos (justicia, salud, procurement)**

### 3. **Generic AS4** (`GenericAS4ProfileHandler.cs`)
**Para integraciones B2B genéricas sin perfil específico**

---

## 📊 Tabla Comparativa Completa

| **Característica** | **PEPPOL AS4** | **eDelivery CEF** | **Generic AS4** |
|-------------------|----------------|-------------------|-----------------|
| **📜 Especificación** | PEPPOL AS4 Profile v2.0 | eDelivery AS4 Profile v1.3 | OASIS AS4 Profile v1.0 |
| **🏢 Organización** | OpenPEPPOL | Comisión Europea | OASIS |
| **🌍 Ámbito** | Europa (Facturación) | Europa (Multi-dominio) | Global |
| | | | |
| **🔐 Firma Digital** | ✅ **OBLIGATORIA** | ✅ **OBLIGATORIA** | ⚠️ Opcional |
| **🔒 Cifrado** | ⚠️ Opcional | ✅ **OBLIGATORIO** | ⚠️ Opcional |
| **📝 Party ID Formato** | `iso6523-actorid-upis::9915:test` | `urn:oasis:names:tc:ebcore:partyid-type:unregistered:{domain}` | Cualquier formato |
| **📋 Propiedades** | 2 requeridas | 2 requeridas | Ninguna obligatoria |
| | `originalSender` | `originalSender` (URI) | - |
| | `finalRecipient` | `finalRecipient` (URI) | - |
| **🎭 Roles** | `defaultRole` | `initiator/responder` | Cualquiera |
| **📄 Documentos** | UBL 2.1 (Invoice, Order, etc.) | XML genérico por dominio | Cualquier tipo |
| **🔑 Algoritmo Firma** | RSA-SHA256 | RSA-SHA256 mínimo | RSA-SHA256 recomendado |
| **🔐 Algoritmo Cifrado** | AES-128-GCM (si se usa) | AES-128-GCM mínimo | AES-128-GCM recomendado |
| **⚖️ Nivel Restricción** | ⭐⭐ Medio | ⭐⭐⭐ Alto | ⭐ Bajo |

---

## 🌐 Casos de Uso de Cada Perfil

### 🛒 **PEPPOL AS4 - Facturación y Procurement Europeo**

**Cuándo usar:**
- Enviar facturas electrónicas entre empresas europeas
- Órdenes de compra B2B/B2G
- Catálogos de productos
- Albaranes (Despatch Advice)
- Compliance con eInvoicing europeo

**Ejemplo Real:**
```
Empresa española → Envía factura UBL → Gobierno alemán
PartyID: iso6523-actorid-upis::9915:test
ProcessID: urn:fdc:peppol.eu:2017:poacc:billing:01:1.0
DocumentType: urn:oasis:names:specification:ubl:schema:xsd:Invoice-2
```

**Red PEPPOL:**
```
┌─────────────┐        ┌─────────────┐        ┌─────────────┐
│  Sender     │  AS4   │  Access     │  AS4   │  Receiver   │
│  (Invoice)  │───────>│  Point (AP) │───────>│  (Gov)      │
│  Spain      │        │  PEPPOL Net │        │  Germany    │
└─────────────┘        └─────────────┘        └─────────────┘
     Firma             Verifica y enruta        Descifra
   opcional            Signature required       y procesa
```

**Referencias Oficiales:**
- 📖 https://docs.peppol.eu/edelivery/as4/specification/
- 📖 https://peppol.org/
- 📖 https://docs.peppol.eu/edelivery/as4/profile/

---

### 🏛️ **eDelivery CEF - Servicios Públicos Europeos**

**Cuándo usar:**
- e-Justice (intercambio de pruebas judiciales entre países)
- e-Health (recetas electrónicas transfronterizas)
- e-CODEX (cooperación judicial europea)
- BRIS (registros mercantiles interconectados)
- EESSI (seguridad social europea)

**Ejemplo Real:**
```
Juzgado francés → Solicita evidencia → Juzgado italiano
PartyID: urn:oasis:names:tc:ebcore:partyid-type:unregistered:e-justice
Service: urn:e-codex:services:evidence-exchange:1.0
Action: Submit
originalSender: urn:country:FR:court:paris
finalRecipient: urn:country:IT:court:roma
```

**Four Corner Model eDelivery:**
```
┌──────────────┐        ┌─────────────┐        ┌─────────────┐        ┌──────────────┐
│ Sender       │        │ C2 Access   │  AS4   │ C3 Access   │        │ Receiver     │
│ (Original)   │───────>│ Point       │───────>│ Point       │───────>│ (Final)      │
│ FR Court     │ Local  │ Sender      │ Secure │ Receiver    │ Local  │ IT Court     │
└──────────────┘        └─────────────┘        └─────────────┘        └──────────────┘
                         Firma + Cifrado       Verifica + Descifra
                         OBLIGATORIOS          Entrega firmada
```

**Dominios eDelivery Soportados:**
| Dominio | Descripción | Service Example |
|---------|-------------|-----------------|
| `e-justice` / `e-codex` | Cooperación judicial europea | `urn:e-codex:services:evidence-exchange:1.0` |
| `e-evidence` | Intercambio de pruebas | `urn:eu:e-evidence:service:evidence-request:1.0` |
| `e-health` / `epsos` | Resúmenes de pacientes, recetas | `urn:eu:ehealth:services:patient-summary:1.0` |
| `e-procurement` | Licitaciones públicas | `urn:eu:procurement:services:tender:1.0` |
| `bris` | Registros mercantiles | `urn:eu:bris:services:company-info:1.0` |
| `eessi` | Seguridad social | `urn:eu:eessi:services:social-security:1.0` |

**Diferencia clave con PEPPOL:**
- **PEPPOL**: Enfocado en facturación/procurement, cifrado opcional
- **eDelivery**: Multi-dominio público, **cifrado obligatorio**, seguridad máxima

**Referencias Oficiales:**
- 📖 https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/AS4+-+1.15
- 📖 https://ec.europa.eu/digital-building-blocks/sites/display/DIGITAL/eDelivery
- 📖 https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/Access+Point+specifications

---

### 🌍 **Generic AS4 - Base Flexible**

**Cuándo usar:**
- Integraciones B2B que no siguen PEPPOL/eDelivery
- Prototipado de soluciones AS4
- Testing de mensajes AS4
- Legacy systems que no cumplen perfiles específicos
- Punto de partida antes de adoptar perfil especializado

**Ejemplo Real:**
```
Sistema ERP → Envía XML custom → Sistema CRM
PartyID: company-a-id (cualquier formato)
Service: urn:mycompany:services:order-processing:1.0
Action: SubmitOrder
Sin propiedades obligatorias
Firma y cifrado según configuración
```

**Arquitectura Genérica:**
```
┌─────────────┐                           ┌─────────────┐
│  Sender     │         AS4 HTTP          │  Receiver   │
│  (Flexible) │─────────────────────────> │  (Flexible) │
│  Any format │    Optional Security      │  Any format │
└─────────────┘                           └─────────────┘
    Mínimo cumplimiento ebMS3 Core
    Máxima flexibilidad de configuración
```

**Validaciones Mínimas:**
- ✅ MessageId requerido
- ✅ Timestamp requerido
- ✅ From/To PartyId requeridos
- ✅ Service y Action requeridos
- ⚠️ Firma y cifrado **opcionales** (solo advertencias)
- ⚠️ Sin propiedades obligatorias
- ⚠️ Sin restricciones de formato Party ID

**Referencias Oficiales:**
- 📖 http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/
- 📖 http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/core/os/ebms_core-3.0-spec-os.pdf
- 📖 https://www.oasis-open.org/committees/tc_home.php?wg_abbrev=ebxml-msg

---

## 🔧 Implementación Técnica

### Estructura de Código

```
Native/Profiles/
├── PeppolProfileHandler.cs          ← PEPPOL AS4 Profile v2.0
├── eDeliveryProfileHandler.cs       ← eDelivery AS4 Profile v1.3
└── GenericAS4ProfileHandler.cs      ← OASIS AS4 Profile v1.0 (base)
```

### Selección Automática de Perfil

El sistema usa **AS4ProfileHandlerFactory** para seleccionar automáticamente el perfil correcto basado en:

1. **ProcessId** (Service)
2. **DocumentType**

```csharp
// Ejemplo: Detección automática
var handler = await factory.GetHandlerAsync(message);

// Si ProcessId contiene "peppol.eu" → PeppolProfileHandler
// Si ProcessId contiene "e-codex" o "e-evidence" → eDeliveryProfileHandler
// Si ProcessId es URN genérico → GenericAS4ProfileHandler
```

### Registro DI

```csharp
// En AS4NativeServiceRegistration.cs
services.AddScoped<IAS4ProfileHandler, PeppolProfileHandler>();
services.AddScoped<IAS4ProfileHandler, eDeliveryProfileHandler>();
services.AddScoped<IAS4ProfileHandler, GenericAS4ProfileHandler>();
services.AddScoped<IAS4ProfileHandlerFactory, AS4ProfileHandlerFactory>();
```

---

## 📝 Requisitos de Seguridad por Perfil

### PEPPOL AS4
```csharp
RequireSignature = true,           // ✅ OBLIGATORIO
RequireEncryption = false,         // ⚠️ Opcional
SignatureAlgorithm = RSA-SHA256,
EncryptionAlgorithm = AES-128-GCM
```

### eDelivery CEF
```csharp
RequireSignature = true,           // ✅ OBLIGATORIO
RequireEncryption = true,          // ✅ OBLIGATORIO
SignatureAlgorithm = RSA-SHA256,
EncryptionAlgorithm = AES-128-GCM  // Mínimo
```

### Generic AS4
```csharp
RequireSignature = false,          // ⚠️ Opcional (advertencia)
RequireEncryption = false,         // ⚠️ Opcional (advertencia)
SignatureAlgorithm = RSA-SHA256,   // Si se activa
EncryptionAlgorithm = AES-128-GCM  // Si se activa
```

---

## 🚀 Ejemplos de Validación

### Validación PEPPOL
```csharp
var result = await peppolHandler.ValidateMessageAsync(message);

// Errores si:
// - From PartyId no tiene formato iso6523
// - Action no está en lista PEPPOL
// - originalSender/finalRecipient ausentes
// - No está firmado digitalmente
```

### Validación eDelivery
```csharp
var result = await eDeliveryHandler.ValidateMessageAsync(message);

// Errores si:
// - Service no es URN
// - originalSender/finalRecipient no son URI válidos
// - No está firmado (OBLIGATORIO)
// - No está cifrado (OBLIGATORIO)
```

### Validación Generic
```csharp
var result = await genericHandler.ValidateMessageAsync(message);

// Solo errores en:
// - MessageId/Timestamp/PartyId/Service/Action ausentes
// Advertencias (no errores) si:
// - No está firmado
// - No está cifrado
```

---

## 📐 Diagrama de Decisión: ¿Qué Perfil Usar?

```
                    ¿Necesitas enviar mensajes AS4?
                                 │
                    ┌────────────┴────────────┐
                    │                         │
              ¿Es facturación            ¿Es servicio
               europea (UBL)?             público EU?
                    │                         │
              ┌─────┴─────┐            ┌─────┴─────┐
              │           │            │           │
            ¿B2B        ¿B2G        ¿e-Justice  ¿e-Health
           empresas?   gobierno?   e-CODEX?   EPSOS?
              │           │            │           │
              ▼           ▼            ▼           ▼
          ┌───────┐   ┌───────┐   ┌──────────┐
          │PEPPOL │   │PEPPOL │   │eDelivery │
          │  AS4  │   │  AS4  │   │   CEF    │
          └───────┘   └───────┘   └──────────┘

              ¿Otra integración B2B genérica?
                           │
                           ▼
                    ┌──────────┐
                    │ Generic  │
                    │   AS4    │
                    └──────────┘
```

---

## 🎓 Resumen: ¿Cuándo Usar Cada Uno?

| Escenario | Perfil Recomendado | Razón |
|-----------|-------------------|-------|
| Factura España → Alemania | **PEPPOL** | Red europea de facturación |
| Solicitud judicial FR → IT | **eDelivery** | e-CODEX para justicia |
| Receta médica ES → PT | **eDelivery** | e-Health transfronterizo |
| ERP custom → CRM custom | **Generic** | Sin restricciones específicas |
| Prototipo de AS4 | **Generic** | Testing flexible |
| Licitación pública EU | **eDelivery** | e-Procurement público |
| Orden de compra B2B | **PEPPOL** | Procurement estandarizado |

---

## ✅ Estado de Implementación

| Componente | Estado | Descripción |
|------------|--------|-------------|
| PeppolProfileHandler | ✅ 100% | Completo con todas las validaciones |
| eDeliveryProfileHandler | ✅ 100% | Completo con Four Corner Model |
| GenericAS4ProfileHandler | ✅ 100% | Completo con validaciones mínimas |
| AS4ProfileHandlerFactory | ✅ 100% | Selección automática de perfiles |
| Registro DI | ✅ 100% | Los 3 perfiles registrados |
| Compilación | ✅ Exitosa | 0 errores, 19 advertencias (async) |

---

## 📚 Referencias Oficiales por Perfil

### PEPPOL AS4
- **Especificación**: https://docs.peppol.eu/edelivery/as4/specification/
- **Network**: https://peppol.org/
- **Conformance**: https://docs.peppol.eu/edelivery/as4/profile/
- **BIS Documents**: https://docs.peppol.eu/poacc/billing/3.0/

### eDelivery CEF
- **AS4 Profile**: https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/AS4+-+1.15
- **Documentation**: https://ec.europa.eu/digital-building-blocks/sites/display/DIGITAL/eDelivery
- **Specs**: https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/Access+Point+specifications
- **Conformance**: https://ec.europa.eu/digital-building-blocks/wikis/display/DIGITAL/Conformance+testing

### Generic AS4
- **OASIS Profile**: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/profiles/AS4-profile/v1.0/
- **ebMS3 Core**: http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/core/os/ebms_core-3.0-spec-os.pdf
- **OASIS TC**: https://www.oasis-open.org/committees/tc_home.php?wg_abbrev=ebxml-msg

---

## 🎯 Conclusión

Ahora tienes **3 perfiles AS4** completos que cubren:

1. ✅ **Facturación europea** (PEPPOL)
2. ✅ **Servicios públicos EU** (eDelivery)
3. ✅ **Integraciones genéricas** (Generic AS4)

**Cada perfil tiene:**
- ✅ Validaciones específicas según su especificación oficial
- ✅ Configuración de seguridad apropiada
- ✅ Formatos de Party ID correctos
- ✅ Referencias a documentación oficial
- ✅ Ejemplos de casos de uso reales

**El sistema selecciona automáticamente el perfil correcto** basado en el contenido del mensaje AS4.
