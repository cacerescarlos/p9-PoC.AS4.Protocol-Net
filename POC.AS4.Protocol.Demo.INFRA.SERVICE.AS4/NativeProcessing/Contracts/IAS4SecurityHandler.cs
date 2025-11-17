using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models.Enums;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.SharedKernel.Models.Enums;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Contracts;

public interface IAS4SecurityHandler
{
    Task<bool> ValidateSignatureAsync(AS4Message message);
    Task<bool> ValidateTimestampAsync(AS4Message message, TimeSpan tolerance);
    Task<bool> ValidateCertificateAsync(AS4Message message);
    Task<byte[]> SignMessageAsync(AS4Message message, string certificatePath, string certificatePassword);
    Task<byte[]> EncryptMessageAsync(AS4Message message, string certificatePath);
}
