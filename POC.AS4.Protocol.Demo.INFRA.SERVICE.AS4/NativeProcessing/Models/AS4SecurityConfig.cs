using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4SecurityConfig
{
    public bool SignatureRequired { get; set; }
    public bool EncryptionRequired { get; set; }
    public bool RequireSignature { get; set; }
    public bool RequireEncryption { get; set; }
    public string? SignatureAlgorithm { get; set; }
    public string? DigestAlgorithm { get; set; }
    public string? EncryptionAlgorithm { get; set; }
    public bool RequireTimestamp { get; set; }
    public TimeSpan TimestampTolerance { get; set; }
    public List<SignatureAlgorithm> AllowedSignatureAlgorithms { get; set; } = new();
    public List<EncryptionAlgorithm> AllowedEncryptionAlgorithms { get; set; } = new();
    public bool TimestampRequired { get; set; }
    public TimeSpan? MaxTimestampAge { get; set; }
}
