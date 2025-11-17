using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;

public class EncryptionAlgorithmInfo
{
    public EncryptionAlgorithm Algorithm { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Uri { get; set; } = string.Empty;
    public int KeySize { get; set; }
    public string Mode { get; set; } = string.Empty;
    public bool IsRecommended { get; set; }
}
