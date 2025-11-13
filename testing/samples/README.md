# AS4 Sample Messages

Esta carpeta contiene mensajes AS4 de ejemplo para diferentes perfiles, diseñados para demostración y pruebas básicas.

## 🚀 Inicio Rápido

### Demo Completa Interactiva
```bash
# Bash/Linux/Mac
cd ../scripts
chmod +x demo-native.sh
./demo-native.sh

# PowerShell/Windows
cd ..\scripts
.\demo-native.ps1
```

### Tests Automáticos
```bash
# Bash
cd ../scripts
./run-tests.sh

# PowerShell
cd ..\scripts
.\run-tests.ps1
```

## 📚 Documentación

- **[POSTMAN-GUIDE.md](../guides/POSTMAN-GUIDE.md)** - 📮 **GUÍA PARA POSTMAN** con instrucciones paso a paso
- **[DEMO-GUIDE.md](../guides/DEMO-GUIDE.md)** - 🎯 **GUÍA COMPLETA DE DEMOSTRACIÓN** con todos los endpoints
- **[TEST-COMMANDS.md](../guides/TEST-COMMANDS.md)** - Comandos individuales curl/PowerShell
- **[JSON-EXAMPLES.md](../guides/JSON-EXAMPLES.md)** - Ejemplos de payloads JSON y respuestas

## 📂 Estructura

```
testing/
├── samples/
│   ├── messages/         # Mensajes XML de ejemplo
│   └── README.md        # Este archivo
├── guides/              # Guías de testing y documentación
└── scripts/             # Scripts de demo y testing automatizado
```

## Archivos Disponibles

### 1. eDelivery Profile
**Archivo:** `eDelivery-UserMessage-Simple.xml`

Mensaje simple siguiendo el perfil eDelivery con:
- Party IDs con tipo URN
- Service con tipo "tc1"
- Properties: originalSender y finalRecipient
- Payload de factura simple

**Características:**
- Formato: SOAP 1.2 + ebMS 3.0
- Perfil: eDelivery
- Caso de uso: Envío de factura electrónica

### 2. PEPPOL Profile
**Archivo:** `PEPPOL-UserMessage-Simple.xml`

Mensaje siguiendo el perfil PEPPOL con:
- Party IDs con esquema ISO 6523 (iso6523-actorid-upis)
- Service y Action con formato PEPPOL específico (busdox-docid-qns)
- Identificadores de documento UBL estándar

**Características:**
- Formato: SOAP 1.2 + ebMS 3.0
- Perfil: PEPPOL (Pan-European Public Procurement OnLine)
- Caso de uso: Factura PEPPOL BIS 3.0

### 3. Generic AS4 Profile
**Archivo:** `Generic-UserMessage-Simple.xml`

Mensaje genérico AS4 con configuración mínima:
- Party IDs simples sin esquema específico
- Service y Action genéricos
- Estructura básica para cualquier caso de uso

**Características:**
- Formato: SOAP 1.2 + ebMS 3.0
- Perfil: Generic AS4
- Caso de uso: Documento de negocio general

## Uso con los Endpoints

### Envío de Mensaje (POST /api/as4/native/send)

```bash
# Ejemplo con eDelivery
curl -X POST http://localhost:5000/api/as4/native/send \
  -H "Content-Type: application/soap+xml" \
  --data-binary @eDelivery-UserMessage-Simple.xml

# Ejemplo con PEPPOL
curl -X POST http://localhost:5000/api/as4/native/send \
  -H "Content-Type: application/soap+xml" \
  --data-binary @PEPPOL-UserMessage-Simple.xml

# Ejemplo con Generic
curl -X POST http://localhost:5000/api/as4/native/send \
  -H "Content-Type: application/soap+xml" \
  --data-binary @Generic-UserMessage-Simple.xml
```

### Recepción de Mensaje (POST /api/as4/native/receive)

```bash
# Simular recepción de mensaje eDelivery
curl -X POST http://localhost:5000/api/as4/native/receive \
  -H "Content-Type: application/soap+xml" \
  --data-binary @eDelivery-UserMessage-Simple.xml
```

## Estructura del Mensaje AS4

Todos los mensajes siguen esta estructura básica:

```xml
<soap:Envelope>
    <soap:Header>
        <eb:Messaging>
            <eb:UserMessage>
                <eb:MessageInfo>          <!-- Metadatos del mensaje -->
                <eb:PartyInfo>            <!-- Información de remitente/destinatario -->
                <eb:CollaborationInfo>    <!-- Servicio y acción -->
                <eb:MessageProperties>    <!-- Propiedades adicionales -->
                <eb:PayloadInfo>          <!-- Referencias a payloads -->
            </eb:UserMessage>
        </eb:Messaging>
    </soap:Header>
    <soap:Body>                           <!-- Contenido del mensaje -->
        <!-- Documento de negocio -->
    </soap:Body>
</soap:Envelope>
```

## Diferencias Clave Entre Perfiles

| Aspecto | eDelivery | PEPPOL | Generic |
|---------|-----------|---------|---------|
| PartyId Type | URN personalizado | iso6523-actorid-upis | Sin tipo |
| Service Format | URN + type attribute | busdox-docid-qns | Texto simple |
| Action Format | Texto simple | busdox-docid-qns | Texto simple |
| Compression | Opcional | Recomendada (gzip) | Opcional |
| Signature | Obligatoria | Obligatoria | Opcional |
| Encryption | Opcional | Opcional | Opcional |

## Próximos Pasos

Esta es la versión **simple demostrativa**. Para configuraciones más avanzadas y realistas se añadirán:

1. **Firmado digital** (XML Signature)
2. **Cifrado** (XML Encryption)
3. **Attachments MIME** (payloads externos)
4. **Receipts y acknowledgments**
5. **Error messages**
6. **Pull requests**
7. **Message compression**

## Notas

- Estos mensajes son para **demostración** y **desarrollo**
- No incluyen seguridad (firma/cifrado) aún
- Los IDs y timestamps deben ser únicos en producción
- Los Party IDs deben seguir los estándares reales de cada perfil
