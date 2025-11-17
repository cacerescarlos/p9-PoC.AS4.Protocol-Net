using Microsoft.AspNetCore.Mvc;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models;

namespace POC.AS4.Protocol.API.Controllers
{
    [ApiController]
    [Route("api/v1/as4")]
    public class AS4ProxyController : ControllerBase
    {
        private readonly IAS4ProxyService _proxyService;

        public AS4ProxyController(IAS4ProxyService proxyService)
        {
            _proxyService = proxyService;
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] AS4SendRequest request)
        {
            var result = await _proxyService.SendMessageAsync(request);

            if (result.IsSuccess)
            {
                return Ok(result);
            }

            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("receive")]
        public async Task<IActionResult> ReceiveMessage()
        {
            var contentBytes = await ReadRequestBodyAsync();
            var headers = ExtractRequestHeaders();

            var request = new AS4ProxyRequest
            {
                MessageContent = contentBytes,
                ContentType = Request.ContentType,
                Headers = headers
            };

            var result = await _proxyService.ReceiveMessageAsync(request);

            if (result.IsSuccess && result.ResponseHeaders != null)
            {
                foreach (var header in result.ResponseHeaders)
                {
                    Response.Headers.TryAdd(header.Key, header.Value);
                }

                return new FileContentResult(result.ResponseContent, "application/xml");
            }

            return StatusCode(result.StatusCode, result.ErrorMessage);
        }

        [HttpPost("extract")]
        public async Task<IActionResult> ExtractMessage()
        {
            var contentBytes = await ReadRequestBodyAsync();

            var request = new AS4ProxyRequest
            {
                MessageContent = contentBytes,
                ContentType = Request.ContentType
            };

            var result = await _proxyService.ExtractMessageAsync(request);

            if (result.IsSuccess)
            {
                return new FileContentResult(result.ResponseContent, "application/xml");
            }

            return StatusCode(result.StatusCode, result.ErrorMessage);
        }

        [HttpGet("health")]
        public async Task<IActionResult> HealthCheck()
        {
            var result = await _proxyService.HealthCheckAsync();
            return Ok(result);
        }

        private async Task<byte[]> ReadRequestBodyAsync()
        {
            using var memoryStream = new MemoryStream();
            await Request.Body.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }

        private Dictionary<string, string[]> ExtractRequestHeaders()
        {
            var headers = new Dictionary<string, string[]>();
            foreach (var header in Request.Headers)
            {
                headers[header.Key] = header.Value.ToArray()!;
            }
            return headers;
        }
    }
}
