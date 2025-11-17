using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;

public class SignatureAlgorithmInfo
{
    public SignatureAlgorithm Algorithm { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Uri { get; set; } = string.Empty;
    public string DigestUri { get; set; } = string.Empty;
    public int MinimumKeySize { get; set; }
    public bool IsRecommended { get; set; }
}
