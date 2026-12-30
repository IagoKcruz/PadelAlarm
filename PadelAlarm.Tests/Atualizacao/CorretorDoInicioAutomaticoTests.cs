using System;
using System.IO;
using System.Linq;
using PadelAlarm.Infrastructure.Atualizacao;
using PadelAlarm.Tests.Persistencia;
using Xunit;

namespace PadelAlarm.Tests.Atualizacao
{
    public sealed class CorretorDoInicioAutomaticoTests : IDisposable
    {
        private const string PastaAtual = @"C:\Pasta Nova\";
        private const string ValorAtual = "\"C:\\Pasta Nova\\PadelAlarm.Desktop.exe\"";

        private readonly string _pasta = Path.Combine(Path.GetTempPath(), "PadelAlarm-" + Guid.NewGuid().ToString("N"));
        private readonly ChaveDeInicioFalsa _chave = new ChaveDeInicioFalsa();
        private readonly DiscosFalsos _discos = new DiscosFalsos();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public CorretorDoInicioAutomaticoTests()
        {
            Directory.CreateDirectory(_pasta);
        }

        private string ExecutavelDaOutraPasta
        {
            get { return Path.Combine(_pasta, "PadelAlarm.Desktop.exe"); }
        }

        public void Dispose()
        {
            Directory.Delete(_pasta, true);
        }

        [Fact]
        public void PastaQueMudouDeLugarECorrigidaNoFormatoDoCmd()
        {
            _chave.Valor = "\"" + ExecutavelDaOutraPasta + "\"";

            Conferir();

            Assert.Equal(new[] { ValorAtual }, _chave.Gravados);
            string aviso = Assert.Single(_registro.Avisos);
            Assert.Contains(ExecutavelDaOutraPasta, aviso);
            Assert.Contains(@"C:\Pasta Nova\PadelAlarm.Desktop.exe", aviso);
            Assert.Empty(_registro.Falhas);
        }

        [Fact]
        public void PastaApontadaQueNaoExisteMaisTambemECorrigida()
        {
            _chave.Valor = "\"" + Path.Combine(_pasta, "apagada", "PadelAlarm.Desktop.exe") + "\"";

            Conferir();

            Assert.Equal(new[] { ValorAtual }, _chave.Gravados);
        }

        [Fact]
        public void OutraCopiaQueAindaExisteFicaComOInicioAutomatico()
        {
            File.WriteAllText(ExecutavelDaOutraPasta, string.Empty);
            _chave.Valor = "\"" + ExecutavelDaOutraPasta + "\"";

            Conferir();

            Assert.Empty(_chave.Gravados);
            Assert.Contains(ExecutavelDaOutraPasta, Assert.Single(_registro.Avisos));
        }

        [Fact]
        public void PendriveOuRedeForaDoArSoVaiParaORegistro()
        {
            _discos.FixoEPronto = false;
            _chave.Valor = "\"" + ExecutavelDaOutraPasta + "\"";

            Conferir();

            Assert.Empty(_chave.Gravados);
            Assert.Equal(new[] { ExecutavelDaOutraPasta }, _discos.Consultados);
            Assert.Contains(ExecutavelDaOutraPasta, Assert.Single(_registro.Avisos));
            Assert.Empty(_registro.Falhas);
        }

        /// <summary>Com os discos de verdade, pelo mesmo caminho que o programa usa.</summary>
        [Fact]
        public void UnidadeQueNaoEstaNoPcNaoPerdeOInicioAutomatico()
        {
            string raiz = Enumerable.Range('D', 'Z' - 'D' + 1)
                .Select(letra => (char)letra + ":\\")
                .First(unidade => Directory.GetLogicalDrives().All(
                    ligada => !string.Equals(ligada, unidade, StringComparison.OrdinalIgnoreCase)));
            _chave.Valor = "\"" + raiz + "PadelAlarm\\PadelAlarm.Desktop.exe\"";

            new CorretorDoInicioAutomatico(_chave, _registro, PastaAtual).Conferir();

            Assert.Empty(_chave.Gravados);
            Assert.Contains(raiz + "PadelAlarm", Assert.Single(_registro.Avisos));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(ValorAtual)]
        [InlineData("\"c:\\pasta nova\\padelalarm.desktop.EXE\"")]
        public void DesligadoOuJaCertoNaoGravaNemRegistra(string valor)
        {
            _chave.Valor = valor;

            Conferir();

            Assert.Empty(_chave.Gravados);
            Assert.Empty(_registro.Avisos);
            Assert.Empty(_registro.Falhas);
        }

        [Theory]
        [InlineData("")]
        [InlineData("\"")]
        [InlineData("\"\"")]
        [InlineData(@"C:\Nao Existe\PadelAlarm.Desktop.exe")]
        [InlineData("\"C:\\Nao Existe\\PadelAlarm.Desktop.exe\" /minimizado")]
        [InlineData("\"C:\\Nao Existe\\OutroPrograma.exe\"")]
        [InlineData("\"%ProgramFiles%\\PadelAlarm\\PadelAlarm.Desktop.exe\"")]
        [InlineData("\"PadelAlarm.Desktop.exe\"")]
        public void ValorQueNaoDaParaInterpretarNaoETocado(string valor)
        {
            _chave.Valor = valor;

            Conferir();

            Assert.Empty(_chave.Gravados);
            Assert.Single(_registro.Avisos);
        }

        [Fact]
        public void SemConseguirSaberSeOProgramaExisteNaoMexe()
        {
            _chave.Valor = "\"C:\\pasta|invalida\\PadelAlarm.Desktop.exe\"";

            Conferir();

            Assert.Empty(_chave.Gravados);
            Assert.Single(_registro.Falhas);
        }

        [Fact]
        public void ErroAoLerVaiParaORegistroENaoSobe()
        {
            _chave.FalhaAoLer = new UnauthorizedAccessException("sem acesso");

            Conferir();

            Assert.Contains("sem acesso", Assert.Single(_registro.Falhas));
        }

        [Fact]
        public void ErroAoGravarVaiParaORegistroENaoSobe()
        {
            _chave.Valor = "\"" + ExecutavelDaOutraPasta + "\"";
            _chave.FalhaAoGravar = new UnauthorizedAccessException("sem acesso");

            Conferir();

            Assert.Contains("sem acesso", Assert.Single(_registro.Falhas));
            Assert.Empty(_registro.Avisos);
        }

        private void Conferir()
        {
            new CorretorDoInicioAutomatico(_chave, _registro, PastaAtual, _discos).Conferir();
        }
    }
}
