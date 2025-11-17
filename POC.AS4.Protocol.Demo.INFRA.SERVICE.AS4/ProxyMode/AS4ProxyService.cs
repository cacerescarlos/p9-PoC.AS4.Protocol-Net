using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
﻿using Microsoft.Extensions.Options;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Contracts;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode
{
    public class AS4ProxyService : IAS4ProxyService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AS4Settings _settings;

        public AS4ProxyService(IHttpClientFactory httpClientFactory, IOptions<AS4Settings> settings)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
        }

        public async Task<AS4SendResponse> SendMessageAsync(AS4SendRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("AS4Client");

                var content = new ByteArrayContent(request.XmlContent);
                content.Headers.ContentType = new MediaTypeHeaderValue("application/xml");
                content.Headers.Add("X-Token", _settings.Proxy.AuthToken);

                var encodedDocType = Uri.EscapeDataString(request.DocumentType);
                var encodedProcessId = Uri.EscapeDataString(request.ProcessId);

                var url = $"{_settings.Proxy.SendUrl}/sendas4/{_settings.Proxy.SenderAP}/{_settings.Proxy.ReceiverAP}/{encodedDocType}/{encodedProcessId}/{request.CountryCode}";

                var response = await client.PostAsync(url, content, cancellationToken);
                var responseString = await response.Content.ReadAsStringAsync(cancellationToken);

                return new AS4SendResponse
                {
                    IsSuccess = response.IsSuccessStatusCode,
                    StatusCode = (int)response.StatusCode,
                    ResponseData = responseString,
                    ErrorMessage = !response.IsSuccessStatusCode ? $"Send failed: {response.ReasonPhrase}" : null
                };
            }
            catch (Exception ex)
            {
                return new AS4SendResponse
                {
                    IsSuccess = false,
                    StatusCode = 500,
                    ErrorMessage = $"Send error: {ex.Message}"
                };
            }
        }

        public async Task<AS4ProxyResponse> ReceiveMessageAsync(AS4ProxyRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("AS4Client");

                var cleanedContent = request.MessageContent;

                using var forward = new HttpRequestMessage(HttpMethod.Post, _settings.Proxy.ReceiveUrl + "/as4")
                {
                    Content = new ByteArrayContent(cleanedContent)
                };

                ConfigureContentHeaders(forward.Content, request.ContentType);
                CopyRequestHeaders(forward, request.Headers);

                using var response = await client.SendAsync(forward, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                var responseBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                var responseHeaders = ExtractResponseHeaders(response);

                return new AS4ProxyResponse
                {
                    IsSuccess = response.IsSuccessStatusCode,
                    StatusCode = (int)response.StatusCode,
                    ResponseContent = responseBytes,
                    ResponseHeaders = responseHeaders,
                    ErrorMessage = !response.IsSuccessStatusCode ? $"Receive failed: {response.ReasonPhrase}" : null
                };
            }
            catch (Exception ex)
            {
                return new AS4ProxyResponse
                {
                    IsSuccess = false,
                    StatusCode = 500,
                    ErrorMessage = $"Receive error: {ex.Message}"
                };
            }
        }

        public async Task<AS4ProxyResponse> ExtractMessageAsync(AS4ProxyRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("AS4Client");
                var cleanedContent = request.MessageContent; //CleanAS4Content(request.MessageContent);

                using var forward = new HttpRequestMessage(HttpMethod.Post, _settings.Proxy.ExtractorUrl)
                {
                    Content = new ByteArrayContent(cleanedContent)
                };

                ConfigureContentHeaders(forward.Content, request.ContentType);
                forward.Headers.TryAddWithoutValidation("X-Token", _settings.Proxy.AuthToken);

                using var response = await client.SendAsync(forward, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                var responseBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

                return new AS4ProxyResponse
                {
                    IsSuccess = response.IsSuccessStatusCode,
                    StatusCode = (int)response.StatusCode,
                    ResponseContent = responseBytes,
                    ErrorMessage = !response.IsSuccessStatusCode ?
                        $"Extract failed: {response.ReasonPhrase}. Response: {Encoding.UTF8.GetString(responseBytes)}" : null
                };
            }
            catch (Exception ex)
            {
                return new AS4ProxyResponse
                {
                    IsSuccess = false,
                    StatusCode = 500,
                    ErrorMessage = $"Extract error: {ex.Message}"
                };
            }
        }

        public async Task<AS4HealthResponse> HealthCheckAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("AS4Client");
                var response = await client.GetAsync($"{_settings.Proxy.SendUrl}/as4", cancellationToken);

                return new AS4HealthResponse
                {
                    IsHealthy = response.IsSuccessStatusCode,
                    Status = response.IsSuccessStatusCode ? "Healthy" : "Unhealthy",
                    Details = new Dictionary<string, object>
                    {
                        ["StatusCode"] = (int)response.StatusCode,
                        ["Endpoint"] = _settings.Proxy.SendUrl
                    }
                };
            }
            catch (Exception ex)
            {
                return new AS4HealthResponse
                {
                    IsHealthy = false,
                    Status = "Error",
                    Details = new Dictionary<string, object>
                    {
                        ["Error"] = ex.Message
                    }
                };
            }
        }

        private void ConfigureContentHeaders(HttpContent content, string? contentType)
        {
            if (!string.IsNullOrWhiteSpace(contentType))
            {
                try
                {
                    content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
                }
                catch (FormatException)
                {
                    content.Headers.ContentType = new MediaTypeHeaderValue("multipart/related");
                }
            }
            else
            {
                content.Headers.ContentType = new MediaTypeHeaderValue("multipart/related");
            }
        }

        private void CopyRequestHeaders(HttpRequestMessage request, Dictionary<string, string[]>? headers)
        {
            if (headers == null) return;

            var forbiddenHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Host", "Content-Length", "Transfer-Encoding", "Connection",
                "Expect", "Date", "Upgrade", "Keep-Alive"
            };

            foreach (var header in headers)
            {
                if (string.IsNullOrWhiteSpace(header.Key) || forbiddenHeaders.Contains(header.Key))
                    continue;

                try
                {
                    if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value))
                    {
                        request.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }
                catch
                {
                    // Ignore problematic headers
                }
            }
        }

        private Dictionary<string, string[]> ExtractResponseHeaders(HttpResponseMessage response)
        {
            var responseHeaders = new Dictionary<string, string[]>();
            var restrictedHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Transfer-Encoding", "Connection", "Keep-Alive", "Date", "Server"
            };

            foreach (var header in response.Headers.Concat(response.Content.Headers))
            {
                if (!restrictedHeaders.Contains(header.Key))
                {
                    responseHeaders[header.Key] = header.Value.ToArray();
                }
            }

            return responseHeaders;
        }

        private byte[] CleanAS4Content(byte[] rawContent)
        {
            var contentString = Encoding.UTF8.GetString(rawContent);

            if (contentString.StartsWith("date:", StringComparison.OrdinalIgnoreCase) ||
                contentString.Contains("\nmime-version:", StringComparison.OrdinalIgnoreCase))
            {
                var bodyStart = contentString.IndexOf("\r\n\r\n");
                if (bodyStart == -1) bodyStart = contentString.IndexOf("\n\n");

                if (bodyStart != -1)
                {
                    var cleanContent = contentString.Substring(bodyStart + 4);
                    return Encoding.UTF8.GetBytes(cleanContent);
                }
            }

            return rawContent;
        }
    }
}
