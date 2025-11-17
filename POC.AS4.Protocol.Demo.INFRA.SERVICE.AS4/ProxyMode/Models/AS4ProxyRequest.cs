using System;
using System.Collections.Generic;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models
{
    /// <summary>
    /// Request DTO para proxy AS4 - representa una solicitud HTTP entrante que será reenviada
    /// </summary>
    public class AS4ProxyRequest
    {
        public byte[] MessageContent { get; set; } = Array.Empty<byte>();
        public string? ContentType { get; set; }
        public Dictionary<string, string[]>? Headers { get; set; }
        public string? ClientCertificateBase64 { get; set; }
    }
}
