using System;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class ConfiguradorDeServicosTests
    {
        [Fact]
        public void ServicosDoCoreSaoResolvidosComoInstanciaUnica()
        {
            ServiceCollection services = new ServiceCollection();
            ConfiguradorDeServicos.Registrar(services, new CaminhosDoApp(@"C:\PadelAlarm"));
            services.AddSingleton<IConfiguracaoRepository, ConfiguracaoRepositoryFalso>();
            services.AddSingleton<IRelogio>(new RelogioFalso(DateTime.Today));

            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                Assert.Same(provider.GetRequiredService<IGradeService>(), provider.GetRequiredService<IGradeService>());
                Assert.Equal(
                    @"C:\PadelAlarm\config.json",
                    provider.GetRequiredService<CaminhosDoApp>().ArquivoDeConfiguracao);
            }
        }
    }
}
