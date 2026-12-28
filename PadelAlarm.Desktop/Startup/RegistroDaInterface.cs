using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Startup
{
    /// <summary>
    /// As janelas ficam de fora do container de proposito: ele e descartado antes delas, para a musica voltar ao
    /// volume enquanto o Windows ainda esta encerrando.
    /// </summary>
    internal static class RegistroDaInterface
    {
        public static void Registrar(IServiceCollection services)
        {
            services.AddSingleton<IMensageiro, Mensageiro>();
            services.AddSingleton<ISeletorDeArquivo, SeletorDeArquivo>();
        }
    }
}
