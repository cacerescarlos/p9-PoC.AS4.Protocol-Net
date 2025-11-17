using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.Settings;
﻿using Microsoft.Extensions.Options;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.ProxyMode.Http
{
    public class AS4HttpClientService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AS4Settings _settings;

        public AS4HttpClientService(IHttpClientFactory httpClientFactory, IOptions<AS4Settings> settings)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
        }

        public HttpClient CreateRobustAS4Client()
        {
            var handler = new HttpClientHandler()
            {
                ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) =>
                    !_settings.Transport.ValidateSSL || sslPolicyErrors == System.Net.Security.SslPolicyErrors.None,
                UseDefaultCredentials = false,
                UseCookies = false,
                UseProxy = _settings.Transport.UseProxy
            };

            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromMinutes(_settings.Transport.TimeoutMinutes)
            };

            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "AS4-Gateway/1.0");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "*/*");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Encoding", "identity");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Connection", "close");

            return client;
        }
    }
}
