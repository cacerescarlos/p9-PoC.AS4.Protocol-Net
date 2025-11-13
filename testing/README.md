# Testing & Samples

Esta carpeta contiene todo lo relacionado con pruebas, demostración y mensajes de ejemplo para el protocolo AS4.

## 📂 Estructura

```
testing/
├── samples/              # Mensajes AS4 de ejemplo
│   ├── messages/         # Archivos XML de mensajes AS4
│   └── README.md         # Documentación de samples
├── guides/               # Guías de testing
│   ├── POSTMAN-GUIDE.md  # Guía completa para testing con Postman
│   ├── DEMO-GUIDE.md     # Guía de demostración paso a paso
│   ├── TEST-COMMANDS.md  # Comandos curl/PowerShell individuales
│   └── JSON-EXAMPLES.md  # Ejemplos de payloads y respuestas JSON
├── scripts/              # Scripts de automatización
│   ├── demo-native.sh    # Demo interactiva (Bash)
│   ├── demo-native.ps1   # Demo interactiva (PowerShell)
│   ├── run-tests.sh      # Suite de tests (Bash)
│   └── run-tests.ps1     # Suite de tests (PowerShell)
└── README.md             # Este archivo
```

## 🚀 Inicio Rápido

### Opción 1: Demo Interactiva (Recomendada)

Ejecuta una demostración completa paso a paso de todos los endpoints:

```bash
# Bash/Linux/Mac
cd scripts
chmod +x demo-native.sh
./demo-native.sh

# PowerShell/Windows
cd scripts
.\demo-native.ps1
```

### Opción 2: Tests Automáticos

Ejecuta todos los tests de forma automatizada:

```bash
# Bash
cd scripts
./run-tests.sh

# PowerShell
cd scripts
.\run-tests.ps1
```

### Opción 3: Postman

Importa y usa la colección completa de Postman:

1. Ver [guía completa de Postman](guides/POSTMAN-GUIDE.md)
2. Configurar environment variables
3. Ejecutar requests individuales o toda la colección

### Opción 4: Comandos Individuales

Para testing manual con curl o Invoke-WebRequest:

- Ver [TEST-COMMANDS.md](guides/TEST-COMMANDS.md) para comandos listos para usar

## 📚 Documentación

| Guía | Descripción | Recomendada Para |
|------|-------------|------------------|
| [POSTMAN-GUIDE.md](guides/POSTMAN-GUIDE.md) | Guía completa paso a paso para Postman | Testing manual, exploración de API |
| [DEMO-GUIDE.md](guides/DEMO-GUIDE.md) | Demostración completa con todos los endpoints | Presentaciones, demos en vivo |
| [TEST-COMMANDS.md](guides/TEST-COMMANDS.md) | Comandos curl y PowerShell individuales | Testing rápido, debugging |
| [JSON-EXAMPLES.md](guides/JSON-EXAMPLES.md) | Ejemplos de payloads y respuestas | Desarrollo, integración |

## 📨 Mensajes de Ejemplo

Los mensajes XML están en `samples/messages/`:

- **eDelivery-UserMessage-Simple.xml** - Perfil eDelivery (factura electrónica)
- **PEPPOL-UserMessage-Simple.xml** - Perfil PEPPOL (orden de compra)
- **Generic-UserMessage-Simple.xml** - Perfil genérico AS4
- **Error-Simple.xml** - Mensaje de error AS4
- **Receipt-Simple.xml** - Mensaje de recibo/receipt AS4

Ver [samples/README.md](samples/README.md) para detalles de cada mensaje.

## 🔧 Configuración

### Variables de Entorno

Puedes configurar la URL base de la API:

```bash
# Bash
export API_URL="https://localhost:44346"

# PowerShell
$env:API_URL = "https://localhost:44346"
```

Por defecto usa: `http://localhost:5000`

### Requisitos

- **.NET 8.0** - Para ejecutar la API
- **curl** (Bash) o **PowerShell 7+** (Windows)
- **jq** (opcional, para formatear JSON en Bash)
- **Postman** (opcional, para testing con GUI)

## 🎯 Endpoints Disponibles

| Endpoint | Método | Descripción |
|----------|--------|-------------|
| `/api/as4/native/parse` | POST | Parsear mensaje AS4 sin procesarlo |
| `/api/as4/native/process` | POST | Procesar mensaje AS4 completo |
| `/api/as4/native/validate-structure` | POST | Validar estructura del mensaje |
| `/api/as4/native/validate-profile` | POST | Validar conformidad con perfil específico |
| `/api/as4/native/generate-receipt` | POST | Generar receipt/recibo AS4 |

## 📖 Flujo de Testing Recomendado

1. **Health Check** - Verificar que la API está corriendo
2. **Parse** - Extraer información del mensaje sin procesarlo
3. **Validate Structure** - Verificar estructura básica AS4
4. **Validate Profile** - Validar contra perfil específico (eDelivery, PEPPOL, Generic)
5. **Process** - Procesamiento completo del mensaje
6. **Generate Receipt** - Generar recibo de confirmación

## 🐛 Troubleshooting

### Error: "Connection refused"
- Verifica que la API esté corriendo: `cd ../POC.AS4.Protocol.API && dotnet run`
- Verifica el puerto correcto (5000 o 44346 para HTTPS)

### Error: "File not found" en scripts
- Asegúrate de ejecutar los scripts desde la carpeta `scripts/`
- Los scripts esperan encontrar los XMLs en `../samples/messages/`

### Error: "Invalid SOAP message"
- Verifica que estés usando `Content-Type: application/soap+xml`
- Verifica que el archivo XML no esté corrupto

Para más ayuda, consulta las guías en `guides/` o revisa la documentación principal en `../docs/`.

## 📝 Última Actualización

**Fecha:** 2025-11-13  
**Fase:** FASE 2 - Reorganización Testing/Samples
