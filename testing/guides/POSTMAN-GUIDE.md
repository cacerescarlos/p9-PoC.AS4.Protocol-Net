# 📮 Guía de Pruebas con Postman - AS4 Native API

## 🎯 Configuración Inicial

### Prerrequisitos
1. Tener **Postman** instalado (Desktop o Web)
2. El servidor API ejecutándose (`dotnet run` en el proyecto API)
3. Verificar que el puerto sea el correcto (por defecto: `https://localhost:44346` o `http://localhost:5000`)

---

## 🔧 Configuración del Proyecto en Postman

### 1. Crear Nueva Colección

1. Abre Postman
2. Click en **"New"** → **"Collection"**
3. Nombre: `AS4 Protocol Native API`
4. Guarda la colección

### 2. Configurar Variables de Entorno

1. Click en **"Environments"** (icono del engranaje)
2. **"Add"** → Nueva environment
3. Nombre: `AS4 Local`
4. Añadir variables:

| Variable | Initial Value | Current Value |
|----------|---------------|---------------|
| `baseUrl` | `https://localhost:44346` | `https://localhost:44346` |
| `apiPath` | `/api/v1/as4/native` | `/api/v1/as4/native` |

5. **Save** y seleccionar este environment

---

## 📝 Endpoint 1: Parse Message (Parseo de Mensaje)

### ⚙️ Configuración del Request

1. **Crear nuevo request:**
   - Click en la colección `AS4 Protocol Native API`
   - Click en **"Add request"**
   - Nombre: `Parse AS4 Message`

2. **Configurar Method y URL:**
   ```
   POST {{baseUrl}}{{apiPath}}/parse
   ```

3. **Headers (Pestaña Headers):**
   
   | Key | Value |
   |-----|-------|
   | `Content-Type` | `application/soap+xml; charset=utf-8` |

4. **Body (Pestaña Body):**
   - Seleccionar **"raw"**
   - Seleccionar **"XML"** en el dropdown (a la derecha)
   - Pegar el siguiente contenido XML:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<soap:Envelope xmlns:soap="http://www.w3.org/2003/05/soap-envelope" 
               xmlns:eb="http://docs.oasis-open.org/ebxml-messaging/ebms/v3.0/ns/core/200704/">
    <soap:Header>
        <eb:Messaging soap:mustUnderstand="true">
            <eb:UserMessage>
                <eb:MessageInfo>
                    <eb:Timestamp>2025-11-13T10:00:00Z</eb:Timestamp>
                    <eb:MessageId>msg-edelivery-001@example.com</eb:MessageId>
                </eb:MessageInfo>
                <eb:PartyInfo>
                    <eb:From>
                        <eb:PartyId type="urn:oasis:names:tc:ebcore:partyid-type:unregistered">urn:edelivery:sender:ES12345</eb:PartyId>
                        <eb:Role>http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator</eb:Role>
                    </eb:From>
                    <eb:To>
                        <eb:PartyId type="urn:oasis:names:tc:ebcore:partyid-type:unregistered">urn:edelivery:receiver:ES67890</eb:PartyId>
                        <eb:Role>http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder</eb:Role>
                    </eb:To>
                </eb:PartyInfo>
                <eb:CollaborationInfo>
                    <eb:Service type="tc1">urn:edelivery:services:invoice</eb:Service>
                    <eb:Action>SubmitInvoice</eb:Action>
                    <eb:ConversationId>conv-edelivery-001</eb:ConversationId>
                </eb:CollaborationInfo>
                <eb:MessageProperties>
                    <eb:Property name="originalSender">company-a@example.com</eb:Property>
                    <eb:Property name="finalRecipient">company-b@example.com</eb:Property>
                </eb:MessageProperties>
                <eb:PayloadInfo>
                    <eb:PartInfo href="cid:payload-invoice-001">
                        <eb:PartProperties>
                            <eb:Property name="MimeType">application/xml</eb:Property>
                            <eb:Property name="CharacterSet">UTF-8</eb:Property>
                        </eb:PartProperties>
                    </eb:PartInfo>
                </eb:PayloadInfo>
            </eb:UserMessage>
        </eb:Messaging>
    </soap:Header>
    <soap:Body>
        <Invoice xmlns="urn:example:invoice">
            <InvoiceNumber>INV-2025-001</InvoiceNumber>
            <Date>2025-11-13</Date>
            <Amount currency="EUR">1000.00</Amount>
            <Description>Sample eDelivery Invoice</Description>
        </Invoice>
    </soap:Body>
</soap:Envelope>
```

5. **SSL Certificate Verification:**
   - Ve a **Settings** (⚙️) → **General**
   - **Desactiva** "SSL certificate verification" (para pruebas locales)
   - Esto es necesario porque el certificado de desarrollo es auto-firmado

### ▶️ Ejecutar el Request

1. Click en **"Send"** (botón azul)
2. Espera la respuesta

### ✅ Respuesta Esperada (Status 200 OK)

```json
{
    "success": true,
    "messageId": "msg-edelivery-001@example.com",
    "refToMessageId": "",
    "timestamp": "2025-11-13T10:00:00Z",
    "messageType": "UserMessage",
    "from": {
        "partyId": "urn:edelivery:sender:ES12345",
        "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator"
    },
    "to": {
        "partyId": "urn:edelivery:receiver:ES67890",
        "role": "http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder"
    },
    "collaboration": {
        "service": "urn:edelivery:services:invoice",
        "action": "SubmitInvoice",
        "conversationId": "conv-edelivery-001"
    },
    "payloads": [],
    "properties": {
        "originalSender": "company-a@example.com",
        "finalRecipient": "company-b@example.com"
    },
    "security": null
}
```

### 🔍 Qué Verifica Este Endpoint

- ✅ **MessageId**: Identificador único del mensaje
- ✅ **Timestamp**: Fecha/hora del mensaje
- ✅ **MessageType**: Tipo de mensaje (UserMessage, Receipt, Error)
- ✅ **From/To**: Información de las partes (sender/receiver)
- ✅ **Collaboration**: Servicio, acción y conversación
- ✅ **Properties**: Propiedades adicionales del mensaje
- ✅ **Security**: Información de seguridad (firma, cifrado)

---

## 🎭 Variantes de Prueba

### Prueba 2: Mensaje PEPPOL

Usar el mismo endpoint pero cambiar el Body por:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<soap:Envelope xmlns:soap="http://www.w3.org/2003/05/soap-envelope" 
               xmlns:eb="http://docs.oasis-open.org/ebxml-messaging/ebms/v3.0/ns/core/200704/">
    <soap:Header>
        <eb:Messaging soap:mustUnderstand="true">
            <eb:UserMessage>
                <eb:MessageInfo>
                    <eb:Timestamp>2025-11-13T10:00:00Z</eb:Timestamp>
                    <eb:MessageId>peppol-msg-001@peppol.eu</eb:MessageId>
                </eb:MessageInfo>
                <eb:PartyInfo>
                    <eb:From>
                        <eb:PartyId type="urn:oasis:names:tc:ebcore:partyid-type:iso6523">0088:9999888877776666</eb:PartyId>
                        <eb:Role>http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/initiator</eb:Role>
                    </eb:From>
                    <eb:To>
                        <eb:PartyId type="urn:oasis:names:tc:ebcore:partyid-type:iso6523">0088:1234567890123</eb:PartyId>
                        <eb:Role>http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/responder</eb:Role>
                    </eb:To>
                </eb:PartyInfo>
                <eb:CollaborationInfo>
                    <eb:Service type="busdox-docid-qns">urn:oasis:names:specification:ubl:schema:xsd:Invoice-2::Invoice##urn:cen.eu:en16931:2017#compliant#urn:fdc:peppol.eu:2017:poacc:billing:3.0::2.1</eb:Service>
                    <eb:Action>http://docs.oasis-open.org/ebxml-msg/ebms/v3.0/ns/core/200704/test</eb:Action>
                    <eb:ConversationId>peppol-conv-001</eb:ConversationId>
                </eb:CollaborationInfo>
                <eb:MessageProperties>
                    <eb:Property name="originalSender">C1</eb:Property>
                    <eb:Property name="finalRecipient">C4</eb:Property>
                </eb:MessageProperties>
            </eb:UserMessage>
        </eb:Messaging>
    </soap:Header>
    <soap:Body>
        <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2">
            <ID>PEPPOL-INV-001</ID>
            <IssueDate>2025-11-13</IssueDate>
        </Invoice>
    </soap:Body>
</soap:Envelope>
```

### Prueba 3: Mensaje Genérico Simple

```xml
<?xml version="1.0" encoding="UTF-8"?>
<soap:Envelope xmlns:soap="http://www.w3.org/2003/05/soap-envelope" 
               xmlns:eb="http://docs.oasis-open.org/ebxml-messaging/ebms/v3.0/ns/core/200704/">
    <soap:Header>
        <eb:Messaging soap:mustUnderstand="true">
            <eb:UserMessage>
                <eb:MessageInfo>
                    <eb:Timestamp>2025-11-13T10:00:00Z</eb:Timestamp>
                    <eb:MessageId>generic-msg-001@example.com</eb:MessageId>
                </eb:MessageInfo>
                <eb:PartyInfo>
                    <eb:From>
                        <eb:PartyId>sender@example.com</eb:PartyId>
                        <eb:Role>sender</eb:Role>
                    </eb:From>
                    <eb:To>
                        <eb:PartyId>receiver@example.com</eb:PartyId>
                        <eb:Role>receiver</eb:Role>
                    </eb:To>
                </eb:PartyInfo>
                <eb:CollaborationInfo>
                    <eb:Service>TestService</eb:Service>
                    <eb:Action>TestAction</eb:Action>
                    <eb:ConversationId>test-conv-001</eb:ConversationId>
                </eb:CollaborationInfo>
            </eb:UserMessage>
        </eb:Messaging>
    </soap:Header>
    <soap:Body>
        <TestMessage>
            <Content>Simple test message</Content>
        </TestMessage>
    </soap:Body>
</soap:Envelope>
```

---

## 🚨 Troubleshooting

### Problema 1: "SSL certificate problem"

**Solución:**
- Ve a **Settings** (⚙️) → **General**
- Desactiva "SSL certificate verification"

### Problema 2: "Connection refused" o "Could not get response"

**Solución:**
- Verifica que el servidor esté corriendo: `dotnet run` en el proyecto API
- Verifica el puerto en la consola del servidor
- Ajusta la variable `baseUrl` en el environment

### Problema 3: Respuesta con campos vacíos

**Solución:**
- Verifica que el **Header** `Content-Type` esté configurado correctamente
- Asegúrate de que el XML esté bien formado (sin errores de sintaxis)
- Verifica que el namespace `xmlns:eb` sea exactamente:
  `http://docs.oasis-open.org/ebxml-messaging/ebms/v3.0/ns/core/200704/`

### Problema 4: Error 400 "Invalid AS4 message format"

**Solución:**
- Verifica que el XML contenga el elemento `<eb:UserMessage>` o `<eb:SignalMessage>`
- Verifica que el namespace sea correcto
- Revisa los logs del servidor para más detalles

### Problema 5: Error 500 "Internal Server Error"

**Solución:**
- Revisa los logs del servidor (consola donde ejecutaste `dotnet run`)
- Busca excepciones o stack traces
- Verifica que todas las dependencias estén correctamente configuradas

---

## 📊 Próximos Endpoints a Probar

Una vez que `/parse` funcione correctamente, prueba estos endpoints en orden:

1. **GET** `/api/v1/as4/native/health` - Verificar estado del sistema
2. **POST** `/api/v1/as4/native/validate-structure` - Validar estructura XML
3. **POST** `/api/v1/as4/native/validate-profile` - Validar contra perfil específico
4. **POST** `/api/v1/as4/native/process` - Procesamiento completo
5. **POST** `/api/v1/as4/native/generate-receipt` - Generar acuse de recibo

Ver **DEMO-GUIDE.md** para detalles completos de cada endpoint.

---

## 💡 Tips de Postman

### 1. Guardar Respuestas como Ejemplos

Después de obtener una respuesta exitosa:
1. Click en **"Save Response"**
2. Nombra el ejemplo: `Success - eDelivery Message`
3. Esto te permite comparar respuestas futuras

### 2. Usar Tests para Validación Automática

En la pestaña **"Tests"** del request, añade:

```javascript
pm.test("Status code is 200", function () {
    pm.response.to.have.status(200);
});

pm.test("Response has success true", function () {
    var jsonData = pm.response.json();
    pm.expect(jsonData.success).to.eql(true);
});

pm.test("MessageId is present", function () {
    var jsonData = pm.response.json();
    pm.expect(jsonData.messageId).to.not.be.empty;
});
```

### 3. Extraer Variables de las Respuestas

En la pestaña **"Tests"**, para guardar el MessageId:

```javascript
var jsonData = pm.response.json();
pm.environment.set("lastMessageId", jsonData.messageId);
```

Luego puedes usarlo en otros requests como: `{{lastMessageId}}`

### 4. Crear Request Pre-scripts

Para generar MessageIds dinámicos, en la pestaña **"Pre-request Script"**:

```javascript
var timestamp = new Date().toISOString();
var messageId = "msg-" + Date.now() + "@example.com";

pm.environment.set("dynamicMessageId", messageId);
pm.environment.set("dynamicTimestamp", timestamp);
```

Luego usa en el XML:
```xml
<eb:MessageId>{{dynamicMessageId}}</eb:MessageId>
<eb:Timestamp>{{dynamicTimestamp}}</eb:Timestamp>
```

---

## 📁 Importar Colección Completa

Para facilitar las pruebas, puedes crear una colección exportable con todos los endpoints.

**Estructura recomendada:**

```
AS4 Protocol Native API/
├── 1. Health Check
├── 2. Parse Message
│   ├── Parse eDelivery
│   ├── Parse PEPPOL
│   └── Parse Generic
├── 3. Validate Structure
├── 4. Validate Profile
│   ├── Validate eDelivery
│   ├── Validate PEPPOL
│   └── Validate Generic
├── 5. Process Message
├── 6. Generate Receipt
└── 7. Storage Operations
    ├── Get Stats
    ├── Search Messages
    └── Get Message by ID
```

---

## 🎓 Recursos Adicionales

- **DEMO-GUIDE.md**: Guía completa con todos los endpoints y ejemplos curl
- **TEST-COMMANDS.md**: Comandos de línea de comando para testing
- **JSON-EXAMPLES.md**: Ejemplos de payloads JSON
- **README.md**: Documentación general de los mensajes de ejemplo

---

## ✅ Checklist de Validación

Antes de reportar que algo no funciona, verifica:

- [ ] El servidor está corriendo (`dotnet run`)
- [ ] El puerto es correcto (verificar en la consola del servidor)
- [ ] SSL verification está desactivado en Postman
- [ ] El Header `Content-Type` está configurado
- [ ] El XML está bien formado (sin errores de sintaxis)
- [ ] El namespace `xmlns:eb` es exactamente el correcto
- [ ] No hay espacios o caracteres extraños en el XML

---

**¡Listo para empezar! 🚀**

Si tienes dudas, revisa los logs del servidor o consulta DEMO-GUIDE.md para más ejemplos.
