# 🚀 Quick Start - AS4 Native Endpoints

## Inicio Rápido

### 1. Iniciar el servidor
```bash
cd POC.AS4.Protocol.API
dotnet run
```

El servidor estará disponible en: `http://localhost:5000`

### 2. Probar con mensajes de ejemplo

**Opción A: Scripts automáticos**
```bash
# Bash/Linux/Mac
cd SampleMessages
chmod +x run-tests.sh
./run-tests.sh

# PowerShell/Windows
cd SampleMessages
.\run-tests.ps1
```

**Opción B: Comandos manuales**
```bash
# Enviar mensaje eDelivery
curl -X POST http://localhost:5000/api/as4/native/send \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/eDelivery-UserMessage-Simple.xml

# Enviar mensaje PEPPOL
curl -X POST http://localhost:5000/api/as4/native/send \
  -H "Content-Type: application/soap+xml" \
  --data-binary @SampleMessages/PEPPOL-UserMessage-Simple.xml

# Consultar mensaje
curl http://localhost:5000/api/as4/native/messages/msg-edelivery-001@example.com
```

### 3. Archivos de ejemplo disponibles

Carpeta `SampleMessages/`:
- ✅ `eDelivery-UserMessage-Simple.xml` - Perfil eDelivery
- ✅ `PEPPOL-UserMessage-Simple.xml` - Perfil PEPPOL
- ✅ `Generic-UserMessage-Simple.xml` - Perfil genérico
- ✅ `Receipt-Simple.xml` - Acuse de recibo
- ✅ `Error-Simple.xml` - Mensaje de error
- 📖 `README.md` - Documentación de los ejemplos
- 📖 `TEST-COMMANDS.md` - Comandos de prueba detallados

## Endpoints Disponibles

### 📤 Envío de Mensajes
- `POST /api/as4/native/send` - Enviar mensaje AS4
- `POST /api/as4/native/receive` - Recibir mensaje AS4

### 🔍 Consultas
- `GET /api/as4/native/messages/{messageId}` - Consultar mensaje
- `POST /api/as4/native/messages/search` - Buscar mensajes
- `GET /api/as4/native/messages/{messageId}/status` - Estado
- `GET /api/as4/native/messages/{messageId}/history` - Historial

### 📊 Información
- `GET /api/as4/native/info` - Info del sistema
- `GET /api/as4/native/stats` - Estadísticas
- `POST /api/as4/native/validate` - Validar mensaje

## Swagger UI

Documentación interactiva: `http://localhost:5000/swagger`

## Estado del Proyecto

✅ **Compilación**: 0 errores  
✅ **Git**: Commit inicial realizado  
✅ **Ejemplos**: 5 archivos AS4 listos  
✅ **Tests**: Scripts bash y PowerShell  
⚠️ **Seguridad**: Sin firma/cifrado (próxima fase)  

## Próximos Pasos

1. ✅ Happy path funcional con ejemplos simples
2. 🔄 Configurar certificados para firma digital
3. 🔄 Implementar cifrado XML
4. 🔄 Añadir attachments MIME
5. 🔄 Configuración avanzada por perfil

Para más detalles, consulta:
- `SampleMessages/README.md` - Documentación de ejemplos
- `SampleMessages/TEST-COMMANDS.md` - Comandos completos
- `IMPLEMENTATION_GUIDE.md` - Guía técnica completa
