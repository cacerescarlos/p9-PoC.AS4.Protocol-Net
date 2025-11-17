using System;
using System.Collections.Generic;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models
{
    /// <summary>
    /// Response DTO para proxy AS4 - representa la respuesta HTTP del servidor backend
    /// </summary>
    public class AS4ProxyResponse
    {
        public bool IsSuccess { get; set; }
        public int StatusCode { get; set; }
        public byte[] ResponseContent { get; set; } = Array.Empty<byte>();
        public Dictionary<string, string[]>? ResponseHeaders { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
