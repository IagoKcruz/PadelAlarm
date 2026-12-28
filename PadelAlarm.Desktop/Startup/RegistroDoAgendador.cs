using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Registro;
using PadelAlarm.Infrastructure.Relogio;

namespace PadelAlarm.Desktop.Startup
{
    /// <summary>Preenchido pelo agente agendador na Onda 2: IAgendador, IRelogio, registro e marcador.</summary>
    internal static class RegistroDoAgendador
    {
        public static void Registrar(IServiceCollection services)
        {
            services.AddSingleton<IRelogio, RelogioDoSistema>();
            services.AddSingleton<IRegistroDeBips, RegistroDeBipsEmArquivo>();
            services.AddSingleton<IMarcadorDeVerificacao, MarcadorDeVerificacaoEmArquivo>();
            services.AddSingleton<IAgendador, AgendadorService>();
        }
    }
}
