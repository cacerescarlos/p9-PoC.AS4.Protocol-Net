using System;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models
{
    /// <summary>
    /// Request simplificado para envío de documentos AS4
    /// </summary>
    public class AS4SendRequest
    {
        public string SenderId { get; set; } = string.Empty;
        public string ReceiverId { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string ProcessId { get; set; } = string.Empty;
        public byte[] XmlContent { get; set; } = Array.Empty<byte>();
        public string CountryCode { get; set; } = "FR";
    }
}
