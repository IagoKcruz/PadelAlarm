using System;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Storage;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>Arquivo de versao mais nova, ou que a migracao nao conseguiu converter: ninguem encosta nele.</summary>
    public sealed class ArquivoProtegidoTests : IDisposable
    {
        private static readonly string Exemplos = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs");

        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Theory]
        [InlineData("\"versaoDoEsquema\": 4")]
        [InlineData("\"versaoDoEsquema\": 99")]
        [InlineData("\"versao\": 4")]
        public void VersaoMaisNovaFicaIntacta(string versao)
        {
            string conteudo = File.ReadAllText(Path.Combine(Exemplos, "config-v3.json"))
                .Replace("\"versaoDoEsquema\": 3", versao);
            File.WriteAllText(_pasta.Config, conteudo);

            VerificarIntacto(MigradorDeConfiguracao.CriarPadrao(), "versão mais nova");
        }

        [Fact]
        public void MigracaoQueEstouraDeixaOArquivoIntacto()
        {
            File.Copy(Path.Combine(Exemplos, "config-v2.json"), _pasta.Config);

            VerificarIntacto(
                new MigradorDeConfiguracao(3, new MigracaoFalsa(2, json => throw new InvalidOperationException("defeito"))),
                "não pôde ser convertido");
            Assert.Contains("defeito", _registro.Falhas.Single());
        }

        [Fact]
        public void MigracaoQueEstouraNoSegundoSaltoTambem()
        {
            File.Copy(Path.Combine(Exemplos, "config-v1.json"), _pasta.Config);

            VerificarIntacto(
                new MigradorDeConfiguracao(
                    3,
                    new Migracao1Para2(),
                    new MigracaoFalsa(2, json => throw new InvalidOperationException("defeito"))),
                "não pôde ser convertido");
        }

        [Fact]
        public void MigracaoComResultadoIlegivelDeixaOArquivoIntacto()
        {
            File.Copy(Path.Combine(Exemplos, "config-v2.json"), _pasta.Config);

            VerificarIntacto(
                new MigradorDeConfiguracao(3, new MigracaoFalsa(2, json => json.Remove("horarios"))),
                "não pôde ser convertido");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void VersaoSemMigracaoFicaIntacta(int versao)
        {
            File.WriteAllText(
                _pasta.Config,
                File.ReadAllText(Path.Combine(Exemplos, "config-v2.json"))
                    .Replace("\"versao\": 2", "\"versao\": " + versao));

            VerificarIntacto(MigradorDeConfiguracao.CriarPadrao(), "não pôde ser convertido");
        }

        private void VerificarIntacto(MigradorDeConfiguracao migrador, string motivo)
        {
            byte[] original = File.ReadAllBytes(_pasta.Config);
            JsonConfiguracaoRepository repository =
                new JsonConfiguracaoRepository(_pasta.Caminhos, _registro, migrador);
            ConfiguracaoService service = new ConfiguracaoService(repository);
            GradeService grade = new GradeService(service, new RelogioFalso(DateTime.Today));

            Assert.Empty(service.Atual.Grade.Horarios);
            Assert.Contains(motivo, service.AvisoDeLeitura);
            Assert.True(service.ArquivoProtegido);
            Assert.False(service.Atual.Audio.VolumeConhecido);

            // O reset da meia-noite nao tem o que mudar e nao pode falhar a cada segundo.
            Assert.Equal(0, grade.AplicarReset().Alteradas);
            ConfiguracaoProtegidaException recusa = Assert.Throws<ConfiguracaoProtegidaException>(
                () => service.Alterar(atual => atual.ComAudio(new ConfiguracaoDeAudio(10))));
            Assert.Contains(motivo, recusa.Message);
            Assert.Throws<ConfiguracaoProtegidaException>(
                () => grade.AdicionarHorario(TimeSpan.FromHours(6), TimeSpan.FromHours(7)));

            Assert.Empty(service.Atual.Grade.Horarios);
            service.ManterVolumeEmMemoria(35);
            Assert.Equal(35, service.Atual.Audio.VolumeMusica);
            Assert.True(service.Atual.Audio.VolumeConhecido);
            Assert.Equal(original, File.ReadAllBytes(_pasta.Config));
            Assert.Equal(new[] { _pasta.Config }, Directory.GetFiles(_pasta.Caminho));
            Assert.Single(_registro.Falhas);
        }
    }
}
