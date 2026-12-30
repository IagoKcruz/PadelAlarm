using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Desktop.Startup
{
    public static class ConfiguradorDeServicos
    {
        public static ServiceProvider Criar(CaminhosDoApp caminhos)
        {
            ServiceCollection services = new ServiceCollection();
            Registrar(services, caminhos);
            return services.BuildServiceProvider();
        }

        public static void Registrar(IServiceCollection services, CaminhosDoApp caminhos)
        {
            services.AddSingleton(caminhos);
            services.AddSingleton<IConfiguracaoService, ConfiguracaoService>();
            services.AddSingleton<IGradeService, GradeService>();

            // Um arquivo por camada, para mudancas em paralelo nao conflitarem.
            RegistroDeAudio.Registrar(services);
            RegistroDePersistencia.Registrar(services);
            RegistroDoAgendador.Registrar(services);
            RegistroDaInterface.Registrar(services);
            RegistroDaAtualizacao.Registrar(services);
        }
    }
}
