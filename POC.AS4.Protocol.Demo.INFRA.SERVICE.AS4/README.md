🏗️ DISEÑO Y ARQUITECTURA DEL SERVIDOR AS4 ESCALABLE
Analizando tu solución actual y los requerimientos, propongo la siguiente arquitectura para el proyecto de infraestructura AS4:

📋 1. ANÁLISIS DE LA ARQUITECTURA ACTUAL
Basándome en tu PeppolConnectionLocalService.cs, veo que ya tienes:

✅ Patrón Repository/Service bien establecido
✅ Inyección de dependencias con IHttpClientFactory
✅ Settings centralizados con ApplicationSettings
✅ Separación por capas (Domain, Application, Infrastructure)
✅ DTOs específicos para AS4 (RequestAS4ProxyDto, ResponseAS4ProxyDto)
🎯 2. PROPUESTA DE ARQUITECTURA ESCALABLE
2.1 ESTRUCTURA DEL PROYECTO AS4

GS.FR.EDOC.EMP.INFRA.SERVICE.AS4/
├── 📁 Core/                          # Núcleo del protocolo AS4
│   ├── 📄 AS4MessageProcessor.cs     # Procesador principal de mensajes
│   ├── 📄 AS4ProtocolHandler.cs      # Manejo del protocolo AS4
│   └── 📄 AS4ProfileManager.cs       # Gestión de perfiles (Peppol, eDelivery, etc.)
├── 📁 Proxy/                         # Funcionalidad de proxy inicial
│   ├── 📄 AS4ProxyService.cs         # Servicio de proxy transparente
│   ├── 📄 AS4ProxyConfiguration.cs   # Configuración de endpoints
│   └── 📄 AS4ProxyValidator.cs       # Validaciones de proxy
├── 📁 Security/                      # Seguridad AS4
│   ├── 📄 AS4CertificateManager.cs   # Gestión de certificados
│   ├── 📄 AS4SignatureHandler.cs     # Firma digital WS-Security
│   └── 📄 AS4EncryptionHandler.cs    # Cifrado de mensajes
├── 📁 Transport/                     # Capa de transporte HTTP
│   ├── 📄 AS4HttpClientService.cs    # Cliente HTTP especializado
│   ├── 📄 AS4ConnectionPooling.cs    # Pool de conexiones optimizado
│   └── 📄 AS4RetryPolicyHandler.cs   # Políticas de reintentos
├── 📁 Profiles/                      # Perfiles específicos AS4
│   ├── 📄 PeppolProfileHandler.cs    # Perfil PEPPOL específico
│   ├── 📄 eDeliveryProfileHandler.cs # Perfil eDelivery EU
│   └── 📄 IAS4ProfileHandler.cs      # Interfaz para perfiles
├── 📁 Monitoring/                    # Observabilidad y monitoreo
│   ├── 📄 AS4MetricsCollector.cs     # Métricas de rendimiento
│   ├── 📄 AS4HealthChecker.cs        # Health checks específicos
│   └── 📄 AS4TelemetryService.cs     # Telemetría distribuida
├── 📁 Storage/                       # Persistencia de estado
│   ├── 📄 AS4MessageRepository.cs    # Repositorio de mensajes
│   ├── 📄 AS4StateManager.cs         # Gestión de estado de mensajes
│   └── 📄 AS4AuditLogger.cs          # Auditoría de transacciones
└── 📁 Configuration/                 # Configuración y registro DI
    ├── 📄 AS4ServiceRegistration.cs  # Registro de servicios
    ├── 📄 AS4Settings.cs             # Settings específicos AS4
    └── 📄 AS4ValidatorSettings.cs    # Configuración de validadores

📚 3. JUSTIFICACIÓN TÉCNICA POR COMPONENTE
3.1 CORE - PROCESADOR DE MENSAJES AS4
Justificación según OASIS AS4 Profile v1.0:

Sección 2.2: "AS4 implementations MUST support the ebMS3 core specification"
Sección 3.1: "Message processing follows specific state transitions"

/// <summary>
/// Procesador principal que implementa el core del protocolo AS4 según OASIS ebMS3
/// 
/// RESPONSABILIDADES:
/// - Procesamiento de UserMessage, Receipt, Error y PullRequest
/// - Gestión del ciclo de vida de mensajes (Draft → Sending → Sent → Acknowledged)
/// - Validación de estructura SOAP según AS4 Profile
/// - Coordinación entre diferentes perfiles AS4
/// 
/// REFERENCIAS:
/// - OASIS AS4 Profile v1.0 - Section 2.2 (Message Processing)
/// - OASIS ebMS3 Core - Section 5.2 (Message State Management)
/// </summary>
public interface IAS4MessageProcessor
{
    Task<AS4ProcessingResult> ProcessInboundMessageAsync(AS4Message message);
    Task<AS4ProcessingResult> ProcessOutboundMessageAsync(AS4Message message);
    Task<AS4ProcessingResult> ProcessReceiptAsync(AS4Receipt receipt);
    Task<AS4ProcessingResult> ProcessErrorAsync(AS4Error error);
}


3.2 PROXY - FUNCIONALIDAD DE GATEWAY TRANSPARENTE
Justificación según RFC 7230 (HTTP/1.1) y AS4 Profile:

RFC 7230 Sección 5.7: "Proxy servers act as intermediaries for requests"
AS4 Profile Sección 4.3: "AS4 gateways SHOULD preserve message integrity"

/// <summary>
/// Servicio de proxy que actúa como gateway transparente hacia Phase4 AP
/// 
/// FUNCIONALIDAD FASE 1 (Proxy Mode):
/// - Reenvío transparente sin modificación de mensajes
/// - Preservación de headers críticos AS4 (SOAPAction, Content-Type)
/// - Mantenimiento de integridad de mensajes multipart/related
/// - Gestión de timeouts y circuit breakers
/// 
/// ESCALABILIDAD FASE 2 (Native Processing):
/// - Procesamiento nativo del protocolo AS4
/// - Validación de firmas digitales
/// - Gestión de receipts y errores
/// - Soporte para múltiples perfiles AS4
/// 
/// REFERENCIAS:
/// - RFC 7230 - HTTP/1.1 Message Syntax and Routing
/// - AS4 Profile v1.0 - Section 4.3 (Gateway Requirements)
/// </summary>
public interface IAS4ProxyService
{
    Task<AS4ProxyResult> ForwardMessageAsync(AS4ProxyRequest request);
    Task<AS4ProxyResult> ExtractContentAsync(AS4ExtractionRequest request);
    Task<AS4HealthResult> CheckUpstreamHealthAsync(string targetEndpoint);
}

3.3 SECURITY - IMPLEMENTACIÓN WS-SECURITY
Justificación según WS-Security 1.1 y AS4 Profile:

AS4 Profile Sección 6: "Security processing follows WS-Security specification"
WS-Security 1.1: "Digital signatures and encryption for SOAP messages"

/// <summary>
/// Gestión de seguridad AS4 según estándares WS-Security
/// 
/// CAPACIDADES:
/// - Firma digital de mensajes usando XML Digital Signature
/// - Cifrado de payloads usando XML Encryption
/// - Validación de certificados X.509
/// - Gestión de tokens de seguridad
/// - Soporte para diferentes algoritmos criptográficos
/// 
/// ALGORITMOS SOPORTADOS (AS4 Profile Mandatory):
/// - Firma: RSA-SHA256, ECDSA-SHA256
/// - Hash: SHA-256, SHA-512
/// - Cifrado: AES-128-GCM, AES-256-GCM
/// - Key Transport: RSA-OAEP
/// 
/// REFERENCIAS:
/// - OASIS AS4 Profile v1.0 - Section 6 (Security)
/// - W3C XML Signature Syntax and Processing v1.1
/// - W3C XML Encryption Syntax and Processing v1.1
/// - OASIS WS-Security 1.1 specification
/// </summary>
public interface IAS4SecurityHandler
{
    Task<byte[]> SignMessageAsync(byte[] messageContent, X509Certificate2 signingCert);
    Task<bool> ValidateSignatureAsync(byte[] signedMessage, X509Certificate2 publicCert);
    Task<byte[]> EncryptMessageAsync(byte[] messageContent, X509Certificate2 encryptionCert);
    Task<byte[]> DecryptMessageAsync(byte[] encryptedMessage, X509Certificate2 decryptionCert);
}

3.4 TRANSPORT - CLIENTE HTTP OPTIMIZADO
Justificación según RFC 7230/7231 y HTTP/2 RFC 7540:

AS4 Profile Sección 3.2: "HTTP transport bindings for AS4 messages"
RFC 7230: "Connection management and message framing"

/// <summary>
/// Cliente HTTP especializado para comunicaciones AS4
/// 
/// OPTIMIZACIONES:
/// - Connection pooling para reutilización de conexiones TCP
/// - HTTP/2 support para multiplexing cuando esté disponible
/// - Compression handling (gzip, deflate) con Content-Encoding
/// - Chunked transfer encoding para mensajes grandes
/// - Configuración de timeouts granular (connect, read, total)
/// 
/// RESILIENCIA:
/// - Circuit breaker pattern para fallos en cascada
/// - Exponential backoff para reintentos
/// - Load balancing entre múltiples endpoints
/// - Health check proactivo de endpoints
/// 
/// REFERENCIAS:
/// - RFC 7230 - HTTP/1.1 Message Syntax and Routing
/// - RFC 7540 - HTTP/2 specification
/// - AS4 Profile v1.0 - Section 3.2 (HTTP Transport)
/// - Microsoft HttpClient best practices
/// </summary>
public interface IAS4HttpClientService
{
    Task<AS4HttpResult> SendAsync(AS4HttpRequest request, CancellationToken cancellationToken);
    Task<AS4HealthResult> HealthCheckAsync(string endpoint, CancellationToken cancellationToken);
    Task<AS4ConnectionInfo> GetConnectionInfoAsync(string endpoint);
}

3.5 PROFILES - SOPORTE MULTI-PERFIL
Justificación según especificaciones de perfiles:

PEPPOL AS4 Profile v2.0: Específico para facturación electrónica europea
eDelivery AS4 Profile: Para administraciones públicas europeas
AS4 Core Profile: Perfil base según OASIS

/// <summary>
/// Gestión de perfiles AS4 específicos según diferentes especificaciones
/// 
/// PERFILES SOPORTADOS:
/// 
/// 1. PEPPOL AS4 Profile v2.0:
///    - Document types: Invoice, Credit Note, Application Response
///    - Process IDs: BIS Billing 3.0, BIS Order Agreement 3.0
///    - Party identification schemes (GLN, DUNS, VAT, etc.)
///    - Specific validation rules for PEPPOL network
/// 
/// 2. eDelivery AS4 Profile:
///    - CEF (Connecting Europe Facility) requirements
///    - European Interoperability Framework compliance
///    - Government-to-Government message exchange
///    - SAML-based authentication mechanisms
/// 
/// 3. Generic AS4 Core Profile:
///    - Base AS4 specification compliance
///    - Custom business document support
///    - Flexible party identification
///    - Custom validation rules
/// 
/// REFERENCIAS:
/// - PEPPOL AS4 Profile v2.0 (OpenPEPPOL AISBL)
/// - eDelivery AS4 Profile v1.14 (European Commission)
/// - OASIS AS4 Profile v1.0 (base specification)
/// </summary>
public interface IAS4ProfileHandler
{
    string ProfileName { get; }
    string ProfileVersion { get; }
    
    Task<AS4ValidationResult> ValidateMessageAsync(AS4Message message);
    Task<AS4ProcessingResult> ProcessInboundAsync(AS4Message message);
    Task<AS4ProcessingResult> ProcessOutboundAsync(AS4Message message);
    Task<AS4Receipt> GenerateReceiptAsync(AS4Message processedMessage);
}


3.6 MONITORING - OBSERVABILIDAD EMPRESARIAL
Justificación según OpenTelemetry y .NET monitoring guidelines:

OpenTelemetry Specification: "Unified observability for distributed systems"
Microsoft .NET monitoring: "Production-ready telemetry and diagnostics"


/// <summary>
/// Sistema de observabilidad y monitoreo para AS4 operations
/// 
/// MÉTRICAS CLAVE (OpenTelemetry compatible):
/// - Message throughput (messages/second, messages/minute)
/// - Processing latency (P50, P95, P99 percentiles)
/// - Error rates by error type and endpoint
/// - Connection pool utilization
/// - Certificate expiration monitoring
/// - Disk space for message storage
/// 
/// TRAZABILIDAD DISTRIBUIDA:
/// - Message correlation IDs across systems
/// - Span tracking for each processing step
/// - Integration with APM tools (Application Insights, Jaeger)
/// - Custom dimensions for business metrics
/// 
/// ALERTAS PROACTIVAS:
/// - SLA breach notifications (processing time > threshold)
/// - Certificate expiration warnings (30, 7, 1 days)
/// - Upstream service availability
/// - Message queue depth monitoring
/// 
/// REFERENCIAS:
/// - OpenTelemetry Specification v1.0
/// - Microsoft Application Insights for .NET
/// - Prometheus metrics best practices
/// - AS4 Profile v1.0 - Section 7 (Monitoring Requirements)
/// </summary>
public interface IAS4MetricsCollector
{
    void RecordMessageProcessed(string profileName, TimeSpan processingTime, bool success);
    void RecordConnectionEvent(string endpoint, AS4ConnectionEventType eventType);
    void RecordSecurityEvent(AS4SecurityEventType eventType, string details);
    void RecordBusinessMetric(string metricName, double value, Dictionary<string, string> dimensions);
}


3.7 STORAGE - PERSISTENCIA DE ESTADO
Justificación según AS4 Profile y ACID compliance:

AS4 Profile Sección 5: "Message state management and persistence"
ACID Properties: "Atomic, Consistent, Isolated, Durable transactions"



🎛️ 4. CONFIGURACIÓN Y ESCALABILIDAD
4.1 Settings Jerárquicos





POC.AS4.Protocol.Demo/
├── 📁 Configuration/           # ✅ Ya existe
├── 📁 Core/                   # ✅ Ya existe  
├── 📁 Models/                 # ✅ Ya existe
├── 📁 Proxy/                  # ✅ Ya existe
├── 📁 Transport/              # ✅ Ya existe
└── 📁 Native/                 # 🆕 NUEVA - Para procesamiento nativo
    ├── 📁 Parsing/            # Parser de mensajes AS4
    ├── 📁 Security/           # WS-Security & certificados
    ├── 📁 Profiles/           # Perfiles específicos (PEPPOL, etc.)
    └── 📁 Storage/            # Persistencia de mensajes