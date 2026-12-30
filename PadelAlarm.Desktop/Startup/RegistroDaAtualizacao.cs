using System;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Atualizacao;

namespace PadelAlarm.Desktop.Startup
{
    /// <summary>Inicio automatico com o Windows. Construir nao le nem grava nada.</summary>
    internal static class RegistroDaAtualizacao
    {
        public static void Registrar(IServiceCollection services)
        {
            services.AddSingleton<IChaveDeInicio, ChaveDeInicioDoWindows>();
            services.AddSingleton(provider => new CorretorDoInicioAutomatico(
                provider.GetRequiredService<IChaveDeInicio>(),
                provider.GetRequiredService<IRegistroDeBips>(),
                AppDomain.CurrentDomain.BaseDirectory));
        }
    }
}
