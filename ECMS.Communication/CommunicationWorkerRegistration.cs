using ECMS.Communication.Adapters;
using ECMS.Contracts.Configuration;
using ECMS.Contracts.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace ECMS.Communication;

public static class CommunicationWorkerRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCommunicationWorker()
        {
            ArgumentNullException.ThrowIfNull(services);

            var configuration = services.BuildServiceProvider()
                .GetRequiredService<CommunicationConfiguration>();

            services.AddSingleton<CommunicationAdapterResolver>();

            if (configuration.Http is not null)
                services.RegisterHttp(configuration);
            if (configuration.Snmp is not null)
                services.RegisterSnmp(configuration);

            services.AddSingleton<CommunicationAdapterResolver>();

            services.AddSingleton<ManagedWorker, CommunicationWorker>();

            return services;
        }

        private void RegisterHttp(CommunicationConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            var builder = WebApplication.CreateBuilder();

            services.AddKeyedSingleton<ICommunicationAdapter, HttpAdapter>("Http");

            var application = builder.Build();

            application.Services
                .GetRequiredService<CommunicationAdapterResolver>()
                .Configure(configuration);

            application.RunAsync();
        }

        private void RegisterSnmp(CommunicationConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            // Placeholder for SNMP registration logic
            services.AddKeyedSingleton<ICommunicationAdapter, SnmpAdapter>("Snmp");
        }
    }
}
