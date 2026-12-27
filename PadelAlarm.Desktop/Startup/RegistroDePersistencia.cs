using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Storage;

namespace PadelAlarm.Desktop.Startup
{
    internal static class RegistroDePersistencia
    {
        public static void Registrar(IServiceCollection services)
        {
            services.AddSingleton<IConfiguracaoRepository, JsonConfiguracaoRepository>();
        }
    }
}
