using ExternalServiceCommunication.Constants;
using ExternalServiceCommunication.Handlers;
using ExternalServiceCommunication.Interfaces;
using ExternalServiceCommunication.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace ExternalServiceCommunication
{
    public static class ServicesRegistration
    {
        public static void AddExternalServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddTransient<HttpLoggerHandler>();
            var retryPolicy = HttpPolicyExtensions
                .HandleTransientHttpError()
                .WaitAndRetryAsync(retryCount: 2, sleepDurationProvider: _ => TimeSpan.FromSeconds(3));
            var externalUrl = configuration.GetSection("ExternalService:BaseURL").Value ?? throw new NullReferenceException();
            services.AddHttpClient($"{HttpConstants.ClientName}", client =>
            {
                client.BaseAddress = new Uri(externalUrl);
                client.Timeout = TimeSpan.FromSeconds(15);
            }).AddHttpMessageHandler<HttpLoggerHandler>().AddPolicyHandler(retryPolicy);
            services.AddTransient<IPersonService, PersonService>();
        }

    }
}
