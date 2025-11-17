namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models
{
    /// <summary>
    /// Response simplificado para envío de documentos AS4
    /// </summary>
    public class AS4SendResponse
    {
        public bool IsSuccess { get; set; }
        public int StatusCode { get; set; }
        public string? MessageId { get; set; }
        public string? ResponseData { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
