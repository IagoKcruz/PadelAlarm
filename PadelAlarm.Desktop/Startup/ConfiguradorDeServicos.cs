using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Desktop.Startup
{
    public static class ConfiguradorDeServicos
    {
        public static ServiceProvider Criar(string pastaBase)
        {
            ServiceCollection services = new ServiceCollection();
            Registrar(services, pastaBase);
            return services.BuildServiceProvider();
        }

        public static void Registrar(IServiceCollection services, string pastaBase)
        {
            services.AddSingleton(new CaminhosDoApp(pastaBase));
            services.AddSingleton<IConfiguracaoService, ConfiguracaoService>();
            services.AddSingleton<IGradeService, GradeService>();

            // Um arquivo por camada, para mudancas em paralelo nao conflitarem.
            RegistroDeAudio.Registrar(services);
            RegistroDePersistencia.Registrar(services);
            RegistroDoAgendador.Registrar(services);
            RegistroDaInterface.Registrar(services);
        }
    }
}
