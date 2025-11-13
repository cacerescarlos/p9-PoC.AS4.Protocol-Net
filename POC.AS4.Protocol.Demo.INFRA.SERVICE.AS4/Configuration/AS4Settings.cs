using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration
{
    /// <summary>
    /// Configuration/AS4Settings.cs - Settings centralizados
    /// </summary>
    public class AS4Settings
    {
        public const string SectionName = "AS4";

        public AS4ProxySettings Proxy { get; set; } = new();
        public AS4TransportSettings Transport { get; set; } = new();
        public AS4SecuritySettings Security { get; set; } = new();
    }

    public class AS4ProxySettings
    {
        public string SendUrl { get; set; } = string.Empty;
        public string ReceiveUrl { get; set; } = string.Empty;
        public string ExtractorUrl { get; set; } = string.Empty;
        public string SenderAP { get; set; } = string.Empty;
        public string ReceiverAP { get; set; } = string.Empty;
        public string AuthToken { get; set; } = string.Empty;
    }

    public class AS4TransportSettings
    {
        public int TimeoutMinutes { get; set; } = 2;
        public int MaxRetries { get; set; } = 3;
        public int RetryDelayMs { get; set; } = 1000;
        public bool ValidateSSL { get; set; } = false;
        public bool UseProxy { get; set; } = false;
    }

    public class AS4SecuritySettings
    {
        public bool ValidateCertificates { get; set; } = false;
        public bool SignMessages { get; set; } = false;
        public bool EncryptPayloads { get; set; } = false;
        public string? DefaultCertificatePath { get; set; }
        public string? DefaultCertificatePassword { get; set; }
        public string? SigningCertificateThumbprint { get; set; }
        public string? EncryptionCertificateThumbprint { get; set; }
    }
}
