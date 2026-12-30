using System;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Infrastructure.Storage;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>Nega a gravacao por permissao de verdade, como em Program Files, e nunca toca no ProgramData real.</summary>
    public sealed class PastaDeDadosTests : IDisposable
    {
        private readonly PastaTemporaria _raiz = new PastaTemporaria();
        private readonly CaminhosDoApp _programa;
        private readonly CaminhosDoApp _alternativa;

        public PastaDeDadosTests()
        {
            _programa = new CaminhosDoApp(Path.Combine(_raiz.Caminho, "programa") + "\\");
            _alternativa = new CaminhosDoApp(Path.Combine(_raiz.Caminho, "dados", "PadelAlarm"));
            Directory.CreateDirectory(_programa.PastaSons);
            Directory.CreateDirectory(_programa.PastaLogs);
            File.WriteAllText(_programa.ArquivoDeConfiguracao, "grade");
            File.WriteAllText(_programa.MarcadorDeVerificacao, "marcador");
            File.WriteAllText(Som(_programa, "gongo.wav"), "som");
        }

        public void Dispose()
        {
            PermitirGravacao(_programa);
            if (Directory.Exists(_alternativa.PastaBase))
            {
                PermitirGravacao(_alternativa);
            }

            _raiz.Dispose();
        }

        [Fact]
        public void PastaComPermissaoEUsadaSemDeixarRastro()
        {
            PastaDeDados dados = Localizar();
            Assert.False(dados.PrecisaDaTravaDosDados);

            CaminhosDoApp caminhos = Preparar(dados);

            Assert.Equal(_programa.PastaBase, caminhos.PastaBase);
            Assert.Empty(caminhos.Avisos);
            Assert.False(Directory.Exists(_alternativa.PastaBase));
            Assert.Equal(new[] { _programa.ArquivoDeConfiguracao }, Directory.GetFiles(_programa.PastaBase));
        }

        [Fact]
        public void PrimeiraVezSemPermissaoLevaTudo()
        {
            NegarGravacao(_programa);
            PastaDeDados dados = Localizar();
            Assert.True(dados.PrecisaDaTravaDosDados);
            Assert.False(Directory.Exists(_alternativa.PastaBase));

            CaminhosDoApp caminhos = Preparar(dados);

            Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
            Assert.Empty(caminhos.Avisos);
            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.Equal("marcador", File.ReadAllText(_alternativa.MarcadorDeVerificacao));
            Assert.Equal("som", File.ReadAllText(Som(_alternativa, "gongo.wav")));
        }

        [Fact]
        public void PrimeiraCopiaInterrompidaRecomeca()
        {
            Directory.CreateDirectory(_alternativa.PastaSons);
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao + ".tmp", "gra");

            Assert.Empty(AbrirSemPermissao().Avisos);

            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void GradePresaNaPrimeiraVezNaoComecaUmaVaziaNaAlternativa()
        {
            using (File.Open(_programa.ArquivoDeConfiguracao, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                CaminhosDoApp caminhos = AbrirSemPermissao();
                Assert.Equal(_programa.PastaBase, caminhos.PastaBase);
                Assert.Contains("Nenhuma alteração", Assert.Single(caminhos.Avisos));
            }

            Assert.Empty(AbrirSemPermissao().Avisos);
            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void MarcadorQueNaoPodeSerCopiadoNaoImpedeAGrade()
        {
            // Uma pasta com o nome do arquivo impede grava-lo.
            Directory.CreateDirectory(_alternativa.MarcadorDeVerificacao);

            Assert.Empty(AbrirSemPermissao().Avisos);
            Assert.True(File.Exists(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void AlternativaQueNaoPodeSerCriadaDeixaAGradeDoProgramaParaLeitura()
        {
            // Um arquivo com o nome da pasta impede cria-la.
            Directory.CreateDirectory(Path.GetDirectoryName(_alternativa.PastaBase));
            File.WriteAllText(_alternativa.PastaBase, string.Empty);

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Equal(_programa.PastaBase, caminhos.PastaBase);
            Assert.Contains("Nenhuma alteração", Assert.Single(caminhos.Avisos));
        }

        [Fact]
        public void AbertoComoAdministradorAvisaQueAGradeEOutra()
        {
            AbrirSemPermissao();
            PermitirGravacao(_programa);
            Assert.Empty(Preparar(Localizar()).Avisos);

            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "grade editada");
            CaminhosDoApp caminhos = Preparar(Localizar());

            Assert.Equal(_programa.PastaBase, caminhos.PastaBase);
            Assert.Contains("administrador", Assert.Single(caminhos.Avisos));
            Assert.Equal("grade editada", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
        }

        [Theory]
        [InlineData("config.json.bak")]
        [InlineData("config.json.bak.1")]
        [InlineData("config.v2.bak.json")]
        [InlineData("config.antes-de-atualizar-1.json")]
        public void QualquerCopiaDeSegurancaMostraQueNaoEAPrimeiraVez(string copia)
        {
            Directory.CreateDirectory(_alternativa.PastaBase);
            File.WriteAllText(Path.Combine(_alternativa.PastaBase, copia), "copia");

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Contains(Path.Combine(_alternativa.PastaBase, copia), Assert.Single(caminhos.Avisos));
            Assert.False(File.Exists(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void UsoNormalNaAlternativaNuncaGanhaAviso()
        {
            Assert.Empty(AbrirSemPermissao().Avisos);
            Directory.CreateDirectory(_alternativa.PastaLogs);
            File.WriteAllText(_alternativa.ObterArquivoDeLog(DateTime.Today), "registro");
            Assert.Empty(AbrirSemPermissao().Avisos);

            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "grade editada");
            Assert.Empty(AbrirSemPermissao().Avisos);
        }

        [Fact]
        public void GradeQueSumiuSemCopiaVoltaDaPastaDoProgramaComAviso()
        {
            AbrirSemPermissao();
            Directory.CreateDirectory(_alternativa.PastaLogs);
            File.WriteAllText(_alternativa.ObterArquivoDeLog(new DateTime(2027, 1, 10)), "registro");
            File.Delete(_alternativa.ArquivoDeConfiguracao);

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
            Assert.Contains("sumiu", Assert.Single(caminhos.Avisos));
            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void ProgramaInstaladoNaPropriaAlternativaUsaATravaDosDados()
        {
            PastaDeDados dados = PastaDeDados.Localizar(
                _programa.PastaBase, _programa.PastaBase.TrimEnd('\\').ToUpperInvariant());

            Assert.True(dados.PrecisaDaTravaDosDados);
            Assert.Empty(Preparar(dados).Avisos);
        }

        [Fact]
        public void ArquivosSomenteLeituraNaoLevamOAtributoJunto()
        {
            string[] arquivos = { _programa.ArquivoDeConfiguracao, _programa.MarcadorDeVerificacao };
            Array.ForEach(arquivos, arquivo => File.SetAttributes(arquivo, FileAttributes.ReadOnly));
            try
            {
                AbrirSemPermissao();
            }
            finally
            {
                Array.ForEach(arquivos, arquivo => File.SetAttributes(arquivo, FileAttributes.Normal));
            }

            Assert.False(new FileInfo(_alternativa.ArquivoDeConfiguracao).IsReadOnly);
            Assert.False(new FileInfo(_alternativa.MarcadorDeVerificacao).IsReadOnly);
        }

        [Fact]
        public void AtualizacaoDosSonsNaoTocaNosDoClube()
        {
            foreach (string nome in new[] { "bip.wav", "sino.wav" })
            {
                File.WriteAllText(Som(_programa, nome), "fabrica 1");
            }

            AbrirSemPermissao();
            File.WriteAllText(Som(_alternativa, "sino.wav"), "do clube");
            File.WriteAllText(Som(_alternativa, "meu.wav"), "meu");

            PermitirGravacao(_programa);
            foreach (string nome in new[] { "bip.wav", "sino.wav", "novo.wav" })
            {
                File.WriteAllText(Som(_programa, nome), "fabrica 2");
            }

            AbrirSemPermissao();
            Assert.Equal("fabrica 1", File.ReadAllText(Som(_alternativa, "bip.wav")));
            Assert.Equal("fabrica 2", File.ReadAllText(Som(_alternativa, "novo.wav")));

            File.WriteAllLines(
                _programa.ListaDeSonsDeFabrica,
                new[] { "# comentario", Hash("fabrica 1") + "  bip.wav", Hash("fabrica 1") + "  sino.wav" });
            AbrirSemPermissao();
            Assert.Equal("fabrica 2", File.ReadAllText(Som(_alternativa, "bip.wav")));
            Assert.Equal("do clube", File.ReadAllText(Som(_alternativa, "sino.wav")));
            Assert.Equal("meu", File.ReadAllText(Som(_alternativa, "meu.wav")));
            Assert.False(File.Exists(_alternativa.ListaDeSonsDeFabrica));
        }

        [Fact]
        public void SomPresoNaoImpedeAAberturaNemOsOutrosSons()
        {
            File.WriteAllText(Som(_programa, "outro.wav"), "outro");
            using (File.Open(Som(_programa, "gongo.wav"), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.Empty(AbrirSemPermissao().Avisos);
            }

            Assert.True(File.Exists(Som(_alternativa, "outro.wav")));
            Assert.False(File.Exists(Som(_alternativa, "gongo.wav")));
        }

        [Fact]
        public void PastaCriadaPodeSerAlteradaPorQualquerUsuarioDoWindows()
        {
            AbrirSemPermissao();
            SecurityIdentifier usuarios = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);

            FileSystemAccessRule regra = File.GetAccessControl(_alternativa.ArquivoDeConfiguracao)
                .GetAccessRules(true, true, typeof(SecurityIdentifier))
                .Cast<FileSystemAccessRule>()
                .First(item => item.IdentityReference.Equals(usuarios));

            Assert.True(regra.IsInherited);
            Assert.True(regra.FileSystemRights.HasFlag(FileSystemRights.Modify));
        }

        /// <summary>Com a virtualizacao do UAC, a gravacao negada pareceria ter dado certo.</summary>
        [Fact]
        public void ExecutavelDeclaraONivelQueDesligaAVirtualizacao()
        {
            string executavel = File.ReadAllText(typeof(AplicativoNaBandeja).Assembly.Location);

            Assert.Contains("requestedExecutionLevel level=\"asInvoker\"", executavel);
        }

        private static string Som(CaminhosDoApp caminhos, string nome)
        {
            return Path.Combine(caminhos.PastaSons, nome);
        }

        private static string Hash(string conteudo)
        {
            using (SHA256 resumo = SHA256.Create())
            {
                byte[] bytes = resumo.ComputeHash(System.Text.Encoding.UTF8.GetBytes(conteudo));
                return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static CaminhosDoApp Preparar(PastaDeDados dados)
        {
            return dados.Preparar(PermissaoDaPasta.LiberarParaTodos);
        }

        private static void NegarGravacao(CaminhosDoApp caminhos)
        {
            PermissaoDeTeste.NegarGravacao(caminhos.PastaBase);
        }

        private static void PermitirGravacao(CaminhosDoApp caminhos)
        {
            PermissaoDeTeste.PermitirGravacao(caminhos.PastaBase);
        }

        private CaminhosDoApp AbrirSemPermissao()
        {
            NegarGravacao(_programa);
            return Preparar(Localizar());
        }

        private PastaDeDados Localizar()
        {
            return PastaDeDados.Localizar(_programa.PastaBase, _alternativa.PastaBase);
        }
    }
}
