using System;
using System.Collections.Generic;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models
{
    /// <summary>
    /// Response para health check del proxy AS4
    /// </summary>
    public class AS4HealthResponse
    {
        public bool IsHealthy { get; set; }
        public string Status { get; set; } = string.Empty;
        public Dictionary<string, object>? Details { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
