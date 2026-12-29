using System;
using System.Collections.Generic;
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
        private IReadOnlyList<string> _registro;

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

            Assert.False(dados.UsaAlternativa);
            Assert.False(dados.PrecisaDaTravaDosDados);
            Assert.Equal(_programa.PastaBase, Preparar(dados).PastaBase);
            Assert.Empty(_registro);
            Assert.False(Directory.Exists(_alternativa.PastaBase));
            Assert.Equal(new[] { _programa.ArquivoDeConfiguracao }, Directory.GetFiles(_programa.PastaBase));
        }

        [Fact]
        public void SemPermissaoLevaTudoEAvisaSoNoLog()
        {
            NegarGravacao(_programa);
            PastaDeDados dados = Localizar();
            Assert.True(dados.UsaAlternativa);
            Assert.True(dados.PrecisaDaTravaDosDados);
            Assert.False(Directory.Exists(_alternativa.PastaBase));

            CaminhosDoApp caminhos = Preparar(dados);

            Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
            Assert.Empty(caminhos.Avisos);
            Assert.Contains(_alternativa.PastaBase, Assert.Single(_registro));
            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.Equal("marcador", File.ReadAllText(_alternativa.MarcadorDeVerificacao));
            Assert.Equal("som", File.ReadAllText(Som(_alternativa, "gongo.wav")));
            Assert.Equal("grade", File.ReadAllText(_programa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void GradeQueSumiuDaAlternativaVoltaDoProgramaComAvisoUmaVez()
        {
            AbrirSemPermissao();
            File.Delete(_alternativa.ArquivoDeConfiguracao);

            Assert.Contains("levou para lá", Assert.Single(AbrirSemPermissao().Avisos));

            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.Single(File.ReadAllLines(_alternativa.ArquivoDeOrigem));
            Assert.Empty(AbrirSemPermissao().Avisos);
        }

        [Fact]
        public void GradeEditadaNoProgramaSegueParaAAlternativaQuandoElaELiberada()
        {
            AbrirSemPermissao();
            File.Delete(_alternativa.ArquivoDeConfiguracao);
            NegarGravacao(_alternativa);
            PermitirGravacao(_programa);

            CaminhosDoApp primeira = Preparar(Localizar());
            Assert.Equal(_programa.PastaBase, primeira.PastaBase);
            Assert.Single(primeira.Avisos);
            File.WriteAllText(primeira.ArquivoDeConfiguracao, "grade editada");

            PermitirGravacao(_alternativa);
            CaminhosDoApp segunda = Preparar(Localizar());

            Assert.Equal(_alternativa.PastaBase, segunda.PastaBase);
            Assert.Contains("levou para lá", Assert.Single(segunda.Avisos));
            Assert.Equal("grade editada", File.ReadAllText(segunda.ArquivoDeConfiguracao));
        }

        [Fact]
        public void PrimeiraCopiaInterrompidaERetomada()
        {
            Directory.CreateDirectory(_alternativa.PastaSons);
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao + ".tmp", "gra");

            Assert.Empty(AbrirSemPermissao().Avisos);

            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.True(File.Exists(_alternativa.ArquivoDeOrigem));
        }

        [Fact]
        public void AbertoComoAdministradorContinuaNaMesmaGrade()
        {
            AbrirSemPermissao();
            PermitirGravacao(_programa);

            Assert.True(Localizar().UsaAlternativa);
        }

        [Fact]
        public void OrigemIlegivelContaComoJaUsada()
        {
            AbrirSemPermissao();
            PermitirGravacao(_programa);
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "grade nova");

            using (File.Open(_alternativa.ArquivoDeOrigem, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                PastaDeDados dados = Localizar();
                Assert.True(dados.UsaAlternativa);
                CaminhosDoApp caminhos = Preparar(dados);
                Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
                Assert.Contains("não conseguiu conferir", Assert.Single(caminhos.Avisos));
            }

            Assert.Equal("grade nova", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void SemConseguirGravarAOrigemContinuaNaAlternativa()
        {
            // Uma pasta com o nome do arquivo impede grava-lo.
            Directory.CreateDirectory(_alternativa.ArquivoDeOrigem);

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
            Assert.Contains("não terminou", Assert.Single(caminhos.Avisos));
            Assert.Equal(caminhos.Avisos[0], _registro[0]);
            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void OutraCopiaDoProgramaNaoEPuxadaParaAAlternativa()
        {
            AbrirSemPermissao();
            string outra = Path.Combine(_raiz.Caminho, "outra");
            Directory.CreateDirectory(outra);

            Assert.False(PastaDeDados.Localizar(outra, _alternativa.PastaBase).UsaAlternativa);
        }

        [Fact]
        public void NaoSobrescreveAGradeQueJaEstaNaAlternativaEAvisaNaTela()
        {
            Directory.CreateDirectory(_alternativa.PastaBase);
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "de outra copia");

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Equal("de outra copia", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.Contains("já tinha outra grade", Assert.Single(caminhos.Avisos));
            Assert.Empty(AbrirSemPermissao().Avisos);
        }

        [Fact]
        public void SemConseguirLevarAGradeLeAOriginalEAvisaNaTela()
        {
            // Um arquivo com o nome da pasta impede cria-la.
            Directory.CreateDirectory(Path.GetDirectoryName(_alternativa.PastaBase));
            File.WriteAllText(_alternativa.PastaBase, string.Empty);

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Equal(_programa.PastaBase, caminhos.PastaBase);
            Assert.Contains("uma das duas pastas", Assert.Single(caminhos.Avisos));
        }

        [Fact]
        public void AlternativaQueDeixouDeAceitarGravacaoContinuaEmUsoEOAvisoSoFalaDela()
        {
            AbrirSemPermissao();
            NegarGravacao(_alternativa);

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
            string aviso = Assert.Single(caminhos.Avisos);
            Assert.Contains("gravação nessa pasta", aviso);
            Assert.Contains(_alternativa.PastaBase, aviso);
            Assert.DoesNotContain(_programa.PastaBase, aviso);
        }

        [Fact]
        public void OutraGradeEFaltaDeGravacaoAparecemJuntas()
        {
            Directory.CreateDirectory(_alternativa.PastaBase);
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "de outra copia");
            NegarGravacao(_alternativa);

            CaminhosDoApp caminhos = AbrirSemPermissao();

            Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
            Assert.Equal(2, caminhos.Avisos.Count);
            Assert.Contains(caminhos.Avisos, aviso => aviso.Contains("já tinha outra grade"));
            Assert.Contains(caminhos.Avisos, aviso => aviso.Contains("gravação nessa pasta"));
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
        public void ProgramaInstaladoNaPropriaAlternativaEInstalacaoComum()
        {
            NegarGravacao(_programa);

            PastaDeDados dados = PastaDeDados.Localizar(
                _programa.PastaBase, _programa.PastaBase.TrimEnd('\\').ToUpperInvariant());

            Assert.False(dados.UsaAlternativa);
            Assert.True(dados.PrecisaDaTravaDosDados);
        }

        [Fact]
        public void GradePresaNaPrimeiraVezNaoComecaUmaVaziaNaAlternativa()
        {
            using (File.Open(_programa.ArquivoDeConfiguracao, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                CaminhosDoApp caminhos = AbrirSemPermissao();
                Assert.Equal(_programa.PastaBase, caminhos.PastaBase);
                Assert.Contains("nem levar os dados", Assert.Single(caminhos.Avisos));
            }

            Assert.Empty(AbrirSemPermissao().Avisos);
            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
        }

        [Fact]
        public void MarcadorQueNaoPodeSerCopiadoNaoInterrompeAMudanca()
        {
            // Uma pasta com o nome do arquivo impede grava-lo.
            Directory.CreateDirectory(_alternativa.MarcadorDeVerificacao);

            Assert.Empty(AbrirSemPermissao().Avisos);
            Assert.True(File.Exists(_alternativa.ArquivoDeOrigem));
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

        private CaminhosDoApp Preparar(PastaDeDados dados)
        {
            return dados.Preparar(PermissaoDaPasta.LiberarParaTodos, out _registro);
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
