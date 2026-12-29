using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Infrastructure.Audio;
using PadelAlarm.Infrastructure.Registro;
using PadelAlarm.Infrastructure.Relogio;
using PadelAlarm.Infrastructure.Storage;
using PadelAlarm.Tests.Interface;
using PadelAlarm.Tests.Persistencia;
using Xunit;

namespace PadelAlarm.Tests.Integracao
{
    /// <summary>
    /// Registro de producao, sem nenhum duble. O audio e so construido: nada aqui pode tocar som nem mudar volume.
    /// </summary>
    public sealed class ContainerCompletoTests : IDisposable
    {
        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly ServiceCollection _services = new ServiceCollection();

        public ContainerCompletoTests()
        {
            ConfiguradorDeServicos.Registrar(_services, _pasta.Caminhos);
        }

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Fact]
        public void TodoServicoRegistradoResolveSemCicloEComoInstanciaUnica()
        {
            ServiceProviderOptions opcoes = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
            using (ServiceProvider provider = _services.BuildServiceProvider(opcoes))
            {
                Assert.All(_services, registro =>
                    Assert.Same(
                        provider.GetRequiredService(registro.ServiceType),
                        provider.GetRequiredService(registro.ServiceType)));
                Assert.Equal(_services.Count, _services.Select(registro => registro.ServiceType).Distinct().Count());

                Assert.IsType<JsonConfiguracaoRepository>(provider.GetRequiredService<IConfiguracaoRepository>());
                Assert.IsType<RegistroDeBipsEmArquivo>(provider.GetRequiredService<IRegistroDeBips>());
                Assert.IsType<RelogioDoSistema>(provider.GetRequiredService<IRelogio>());
                Assert.IsType<AudioService>(provider.GetRequiredService<IAudioService>());
                Assert.IsType<AgendadorService>(provider.GetRequiredService<IAgendador>());
            }
        }

        [Fact]
        public void OrdemInversaDeResolucaoTambemFunciona()
        {
            using (ServiceProvider provider = _services.BuildServiceProvider())
            {
                Assert.All(_services.Reverse(), registro => Assert.NotNull(provider.GetService(registro.ServiceType)));
            }
        }

        [Fact]
        public void AplicativoDaBandejaEMontadoPeloContainerReal()
        {
            ThreadDeTela.Executar(() =>
            {
                using (ServiceProvider provider = ConfiguradorDeServicos.Criar(_pasta.Caminhos))
                using (AplicativoNaBandeja aplicativo =
                    ActivatorUtilities.CreateInstance<AplicativoNaBandeja>(provider, (Action)provider.Dispose))
                {
                    // Iniciar fica de fora de proposito: na abertura o app ajusta o volume do Chrome de verdade.
                    Assert.NotNull(aplicativo.Janela);
                }
            });

            Assert.False(Directory.Exists(_pasta.Caminhos.PastaLogs));
        }
    }
}
