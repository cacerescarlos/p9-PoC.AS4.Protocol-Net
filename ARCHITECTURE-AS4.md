# Diseño de arquitectura — POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4

Fecha: 2025-11-13  
Framework: .NET 8 (netcore8)

Resumen
-------
Este documento describe la arquitectura propuesta para tu proyecto AS4 POC, mapeando responsabilidades a las carpetas del repositorio, describiendo flujos de mensaje (modo nativo y proxy), contratos clave, detalles de DI/configuración, seguridad, pruebas y despliegue. El objetivo es mantener el código modular, testeable y preparado para reemplazar piezas (por ejemplo almacenamiento o transporte) sin cambios en la lógica de negocio.

Visión en capas
----------------
- Configuration — configuración, binding y extensión de DI.
- Core — contratos (interfaces) y modelos/dtos (sin dependencias de infra).
- Features — funcionalidades agrupadas por contexto:
  - NativeProcessing — parsing, procesamiento, perfilado, seguridad, almacenamiento (implementaciones concretas).
  - ProxyMode — proxy/transporte para reenvío de mensajes.
  - Shared — utilidades y excepciones comunes.
- README.md — guía del proyecto y decisiones de diseño.

Principios de diseño
--------------------
- Inversión de dependencias: Core contiene interfaces; Features contiene implementaciones.
- Separation of Concerns: Parser, Processor, Security y Storage son módulos independientes con contratos.
- Configuración mediante Options pattern (IOptions<T>) y binding desde appsettings / variables de entorno.
- Registración de servicios condicionada por el modo (Native vs Proxy) para facilitar despliegues con un solo binario.
- Testabilidad: inyección de repositorios, clientes HTTP y gestores de certificados.
- Extensibilidad: factories y handlers para añadir perfiles/handlers sin cambiar el core.

Componentes clave (contratos)
-----------------------------
- Messaging
  - IAS4MessageParser — parsea mensajes AS4 entrantes (XML, attachments).
  - IAS4MessageProcessor — orquesta validación, seguridad, persistencia y respuesta (Receipts).
  - IAS4MessageRepository — persistencia de mensajes y metadatos (in-memory/DB/blob).
- Security
  - IAS4CertificateManager — obtención y gestión de certificados (thumbprint, pfx, HSM/KeyVault).
  - IAS4SignatureHandler — firma y verificación según perfil.
  - IAS4EncryptionHandler — cifrado/descifrado de payloads.
  - IAS4SecurityHandler — orquesta signing + encryption policies por perfil.
- Profiles
  - IAS4ProfileHandler — reglas específicas de perfil (Peppol, eDelivery, etc).
  - IAS4ProfileHandlerFactory — devuelve handler por nombre/identificador.
- Transport
  - IAS4ProxyService — servicio que actúa como proxy reverso/forwarder.
  - IAS4HttpClient — abstracción de HttpClient para pruebas y resiliencia.

Mapeo de carpetas a responsabilidades
-------------------------------------
- Configuration/DependencyInjection
  - AS4ServiceCollectionExtensions.cs — punto único para registrar servicios en DI y escoger modo.
- Core/Contracts — todas las interfaces (sin implementaciones).
- Core/Models — DTOs y enums.
- Features/NativeProcessing
  - Parsing/AS4MessageParser.cs
  - Processing/AS4MessageProcessor.cs
  - Security/... — implementaciones de security handlers
  - Storage/InMemory — mock para POC; intercambiable por proveedor real.
- Features/ProxyMode
  - AS4ProxyService.cs
  - Clients/AS4HttpClientService.cs
- Features/Shared
  - Exceptions y Utilities

Flujos principales
------------------
1) Flujo "Native Processing" (mensaje entrante)
   - HTTP endpoint/Transport recibe el mensaje AS4 → entrega bytes al IAS4MessageParser.
   - Parser construye AS4Message (modelos), extrae payloads y metadatos.
   - Se consulta IAS4ProfileHandlerFactory para obtener las reglas del perfil.
   - IAS4SecurityHandler valida firmas y descifra payloads según perfil (usa IAS4CertificateManager, IAS4SignatureHandler, IAS4EncryptionHandler).
   - Validaciones de contenido (business validators) → si OK:
     - IAS4MessageRepository almacena mensaje y estado.
     - IAS4MessageProcessor ejecuta la lógica de negocio / encolado / generación de Receipt.
   - Generar AS4Receipt y respuesta HTTP/AS4.

2) Flujo "Proxy Mode" (reenvío simple)
   - Servicio recibe petición / paquete → construye AS4ProxyRequest (Core.Models).
   - AS4ProxyService consulta configuración (routing, endpoint destino) y usa IAS4HttpClient para enviar.
   - Manejo de errores/resiliencia (retries con Polly) y mapeo de respuesta a AS4ProxyResponse.
   - Opcional: persistir request/response en repo.

Registro y DI
-------------
- Usa IOptions<AS4Settings> (binding desde "AS4" section en appsettings.*).
- Un solo método de extensión AddAS4Services(IServiceCollection, IConfiguration) que:
  - Registra contratos comunes.
  - Vincula y registra implementaciones específicas según AS4Settings.Mode (Native|Proxy).
  - Registra HttpClient configurado con Polly si hay transporte HTTP.
- Beneficio: cambiar modo con una variable de configuración.

Seguridad
---------
- Certificados:
  - POC: lectura de archivos PFX protegidos por contraseña o certificado en store local.
  - Recomendado para producción: Azure Key Vault / AWS KMS / HSM.
- Firma / Cifrado:
  - Implementaciones por perfil (Strategy pattern). IAS4SignatureHandler and IAS4EncryptionHandler exponen operaciones atómicas.
- Almacenamiento de secretos:
  - No en repo. Usar secrets managers o variables de entorno en contenedores.
- Recomendación: usar OpenTelemetry + logs sensibles filtrados.

Persistencia / Estado
---------------------
- POC: InMemory implementations en Features/NativeProcessing/Storage/InMemory.
- Producción: implementar provider de persistencia (EF Core + SQL, Cosmos, Blob) que implemente IAS4MessageRepository e IAS4StateManager.
- Considerar un esquema para el estado del mensaje (RECEIVED, PROCESSING, DELIVERED, FAILED) para retrys y reconciliación.

Resiliencia / Retries
---------------------
- Para transporte HTTP usar Polly:
  - Retry con exponencial backoff.
  - Circuit Breaker para endpoints remotos inconsistente.
- Implementar idempotencia en processors para reintentos seguros (MessageId, digest).

Observabilidad
--------------
- Microsoft.Extensions.Logging con logs estructurados (serilog opcional).
- CorrelationId en cabeceras para trazabilidad completa (incluye en receipts y logs).
- Exponer health checks (Microsoft.Extensions.Diagnostics.HealthChecks).
- Telemetría: OpenTelemetry para traces y métricas.

Testing
-------
- Unit tests:
  - Parsers, Processors, SecurityHandlers con certificados de prueba.
  - Repositorios in-memory para tests.
- Integration tests:
  - Test server (WebApplicationFactory) + in-memory transport.
  - Contract tests para perfiles (e.g., Peppol) con fixtures.
- Mocks:
  - Abstraer HttpClient (IAS4HttpClient) e inyectar fake in tests.

CI/CD y despliegue
------------------
- Contenerizar con Dockerfile guiado a net8.
- Entorno: variables/secretos para AS4Settings y certificados (mounts, secret store).
- Pipelines:
  - Build, tests, image push, despliegue.
- Health/readiness probes para orquestadores.

Extensiones y roadmap
---------------------
- Añadir provider de persistencia (task).
- Integración con KeyVault/HSM para keys.
- Módulo de monitoring (alerts, dashboards).
- Soporte para filas (RabbitMQ/Service Bus) para desacoplar procesamiento interno.

Decisiones y trade-offs
-----------------------
- InMemory storage es rápido para POC; no apto para producción.
- Centralizar DI facilita despliegues multi-modo pero requiere pruebas de configuración.
- Mantener modelos en Core asegura que otras librerías (clients, tests) no dependan de infra.

Ejemplo de configuración (appsettings.json - fragmento)
--------------------------------------------------------
AS4:
  Mode: "Native"         # "Native" | "Proxy"
  StorageProvider: "InMemory"
  Certificate:
    Source: "File"       # "File" | "Store" | "KeyVault"
    Path: "/secrets/as4cert.pfx"
    Password: "%AS4_CERT_PWD%" # desde env var
  HttpClient:
    BaseAddress: "https://partner.example/api"
    RetryCount: 3

Conclusión
----------
Esta arquitectura te da un camino claro para evolucionar el POC a producción: separar contratos (Core) de implementaciones (Features), usar factories para perfiles y handlers, emplear el pattern Options + DI y diseñar puntos de extensión (storage, transport, security). Abajo incluí ejemplos de archivos de configuración/DI para arrancar el proyecto.
