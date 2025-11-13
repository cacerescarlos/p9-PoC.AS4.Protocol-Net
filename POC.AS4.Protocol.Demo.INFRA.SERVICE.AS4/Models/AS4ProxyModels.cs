using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Models
{
    /// <summary>
    ///  AS4ProxyModels.cs - DTOs estandarizados
    /// </summary>
    public class AS4ProxyRequest
    {
        public byte[] MessageContent { get; set; } = Array.Empty<byte>();
        public string? ContentType { get; set; }
        public Dictionary<string, string[]>? Headers { get; set; }
        public string? ClientCertificateBase64 { get; set; }
    }

    public class AS4ProxyResponse
    {
        public bool IsSuccess { get; set; }
        public int StatusCode { get; set; }
        public byte[] ResponseContent { get; set; } = Array.Empty<byte>();
        public Dictionary<string, string[]>? ResponseHeaders { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class AS4SendRequest
    {
        public string SenderId { get; set; } = string.Empty;
        public string ReceiverId { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string ProcessId { get; set; } = string.Empty;
        public byte[] XmlContent { get; set; } = Array.Empty<byte>();
        public string CountryCode { get; set; } = "FR";
    }

    public class AS4SendResponse
    {
        public bool IsSuccess { get; set; }
        public int StatusCode { get; set; }
        public string? MessageId { get; set; }
        public string? ResponseData { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class AS4HealthResponse
    {
        public bool IsHealthy { get; set; }
        public string Status { get; set; } = string.Empty;
        public Dictionary<string, object>? Details { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
