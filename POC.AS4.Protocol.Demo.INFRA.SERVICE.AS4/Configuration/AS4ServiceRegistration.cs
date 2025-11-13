using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Core;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Proxy;
using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Transport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration
{
    public static class AS4ServiceRegistration
    {
        public static IServiceCollection AddAS4Services(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<AS4Settings>(configuration.GetSection(AS4Settings.SectionName));

            services.AddHttpClient("AS4Client", client =>
            {
                client.DefaultRequestHeaders.Add("User-Agent", "AS4-Gateway/1.0");
                client.DefaultRequestHeaders.Add("Accept", "application/soap+xml, multipart/related, */*");
            })
            .ConfigurePrimaryHttpMessageHandler<AS4HttpClientHandler>();

            services.AddScoped<AS4HttpClientHandler>();
            services.AddScoped<AS4HttpClientService>();
            services.AddScoped<IAS4ProxyService, AS4ProxyService>();

            return services;
        }
    }

    public class AS4HttpClientHandler : HttpClientHandler
    {
        private readonly AS4Settings _settings;

        public AS4HttpClientHandler(IOptions<AS4Settings> settings)
        {
            _settings = settings.Value;

            ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) =>
                !_settings.Transport.ValidateSSL || sslPolicyErrors == System.Net.Security.SslPolicyErrors.None;
            UseDefaultCredentials = false;
            UseCookies = false;
            UseProxy = _settings.Transport.UseProxy;
        }
    }
}
