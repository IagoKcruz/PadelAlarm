using System;
using System.IO;
using System.Linq;
using PadelAlarm.Infrastructure.Storage;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    public sealed class BackupsDeVersaoTests : IDisposable
    {
        private static readonly string ExemploDaVersao2 =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs", "config-v2.json");

        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public BackupsDeVersaoTests()
        {
            File.Copy(ExemploDaVersao2, _pasta.Config);
        }

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Fact]
        public void FicamOsTresMaisRecentes()
        {
            CriarAntigo("config.v11.bak.json", 4);
            CriarAntigo("config.v12.bak.json", 1);
            CriarAntigo("config.v13.bak.json", 3);
            CriarAntigo("config.v14.bak.json", 2);

            Carregar();

            Assert.Equal(
                new[] { "config.json", "config.v12.bak.json", "config.v14.bak.json", "config.v2.bak.json" }, Listar());
        }

        [Fact]
        public void OBackupQueJaExistiaIgualNaoEApagadoPorSerAntigo()
        {
            File.Copy(ExemploDaVersao2, _pasta.Caminhos.ObterBackupDaVersao(2));
            File.SetLastWriteTimeUtc(_pasta.Caminhos.ObterBackupDaVersao(2), DateTime.UtcNow.AddDays(-99));
            CriarAntigo("config.v11.bak.json", 3);
            CriarAntigo("config.v12.bak.json", 2);
            CriarAntigo("config.v13.bak.json", 1);

            Carregar();

            Assert.Equal(
                new[] { "config.json", "config.v12.bak.json", "config.v13.bak.json", "config.v2.bak.json" }, Listar());
        }

        [Fact]
        public void SoApagaArquivoComONomeExatoDoBackup()
        {
            string[] alheios =
            {
                "config.json.bak", "config.json.bak.1", "config.json.v1", "config.v2.bak.json.1", "config.v2 (1).bak.json",
                "config.v02.bak.json", "config.vX.bak.json", "config.v2.bak.jsonx", "minha.config.v2.bak.json"
            };
            foreach (string alheio in alheios)
            {
                CriarAntigo(alheio, 50);
            }

            CriarAntigo("config.v11.bak.json", 3);
            CriarAntigo("config.v12.bak.json", 2);
            CriarAntigo("config.v13.bak.json", 1);

            Carregar();

            Assert.All(alheios, alheio => Assert.Equal(alheio, File.ReadAllText(Path.Combine(_pasta.Caminho, alheio))));
            Assert.False(File.Exists(Path.Combine(_pasta.Caminho, "config.v11.bak.json")));
        }

        [Fact]
        public void GravacaoQueFalhaDepoisDoBackupMantemOOriginalETentaDeNovo()
        {
            using (File.Open(_pasta.Config, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.Equal(
                    5,
                    new JsonConfiguracaoRepository(_pasta.Caminhos, _registro).Carregar().Grade.Horarios.Count);
            }

            Assert.Equal(File.ReadAllBytes(ExemploDaVersao2), File.ReadAllBytes(_pasta.Config));
            Assert.Equal(File.ReadAllBytes(ExemploDaVersao2), File.ReadAllBytes(_pasta.Caminhos.ObterBackupDaVersao(2)));
            Assert.Single(_registro.Falhas);
            Assert.Empty(_registro.Avisos);

            _registro.Falhas.Clear();
            Carregar();
            Assert.Single(_registro.Avisos);
            Assert.Contains("versaoDoEsquema", File.ReadAllText(_pasta.Config));
            Assert.DoesNotContain(Listar(), nome => nome.EndsWith(".bak", StringComparison.Ordinal));
        }

        private void Carregar()
        {
            new JsonConfiguracaoRepository(_pasta.Caminhos, _registro).Carregar();
            Assert.Empty(_registro.Falhas);
            Assert.Equal(File.ReadAllBytes(ExemploDaVersao2), File.ReadAllBytes(_pasta.Caminhos.ObterBackupDaVersao(2)));
        }

        private void CriarAntigo(string nome, int dias)
        {
            string caminho = Path.Combine(_pasta.Caminho, nome);
            File.WriteAllText(caminho, nome);
            File.SetLastWriteTimeUtc(caminho, DateTime.UtcNow.AddDays(-dias));
        }

        private string[] Listar()
        {
            return Directory.GetFiles(_pasta.Caminho)
                .Select(Path.GetFileName)
                .OrderBy(nome => nome, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
