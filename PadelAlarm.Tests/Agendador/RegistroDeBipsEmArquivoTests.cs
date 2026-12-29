using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Infrastructure.Registro;
using PadelAlarm.Infrastructure.Relogio;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Agendador
{
    public sealed class RegistroDeBipsEmArquivoTests : IDisposable
    {
        private static readonly DateTime Agora = CenarioDeGrade.Segunda.AddHours(8);

        private readonly string _pasta = Path.Combine(Path.GetTempPath(), "PadelAlarm.Tests-" + Guid.NewGuid());
        private readonly CaminhosDoApp _caminhos;
        private readonly RegistroDeBipsEmArquivo _registro;

        public RegistroDeBipsEmArquivoTests()
        {
            Directory.CreateDirectory(_pasta);
            _caminhos = new CaminhosDoApp(_pasta);
            _registro = new RegistroDeBipsEmArquivo(_caminhos, new RelogioFalso(Agora));
        }

        public void Dispose()
        {
            Directory.Delete(_pasta, true);
        }

        [Fact]
        public void ArquivoAbreNoBlocoDeNotasDoWindows7()
        {
            _registro.RegistrarFalha("dispositivo não encontrado\r\nsegunda linha");
            _registro.RegistrarFalha("outra");

            byte[] conteudo = File.ReadAllBytes(Path.Combine(_caminhos.PastaLogs, "bips-2027-01-04.txt"));
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, conteudo.Take(3));
            Assert.Equal((byte)'\n', conteudo[conteudo.Length - 1]);
            Assert.Equal((byte)'\r', conteudo[conteudo.Length - 2]);
            Assert.Equal(
                new[]
                {
                    "08:00:00  FALHA      dispositivo não encontrado segunda linha",
                    "08:00:00  FALHA      outra"
                },
                _registro.LerDia(Agora));
        }

        [Fact]
        public void DescarteMostraQuandoEraParaTocar()
        {
            Horario horario = new Horario(1, CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("07:15"));
            Bip bip = new Bip(TipoBip.Final, horario, DiaDaSemana.Segunda, Agora.AddMinutes(-45), "sino.wav");

            _registro.RegistrarBipDescartado(bip, "motivo");

            Assert.Equal(
                "08:00:00  NAO TOCOU  final de quadra do horário 06:00-07:15, previsto para 04/01 07:15: motivo",
                Assert.Single(_registro.LerDia(Agora)));
        }

        [Fact]
        public void DiaSemRegistroDevolveVazio()
        {
            Assert.Empty(_registro.LerDia(Agora));
        }

        [Fact]
        public void PastaImpossivelDeCriarNaoLancaExcecao()
        {
            File.WriteAllText(_caminhos.PastaLogs, "um arquivo no lugar da pasta");

            _registro.RegistrarFalha("mensagem");

            Assert.Empty(_registro.LerDia(Agora));
        }

        [Fact]
        public void ConteinerResolveAsTresInterfaces()
        {
            ServiceCollection services = new ServiceCollection();
            ConfiguradorDeServicos.Registrar(services, new CaminhosDoApp(_pasta));
            services.AddSingleton<IConfiguracaoRepository, ConfiguracaoRepositoryFalso>();
            services.AddSingleton<IAudioService, AudioServiceFalso>();

            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                Assert.IsType<RelogioDoSistema>(provider.GetRequiredService<IRelogio>());
                Assert.IsType<RegistroDeBipsEmArquivo>(provider.GetRequiredService<IRegistroDeBips>());
                Assert.IsType<AgendadorService>(provider.GetRequiredService<IAgendador>());
            }
        }
    }
}
