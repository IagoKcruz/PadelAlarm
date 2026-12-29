using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Bandeja;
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
            File.WriteAllText(_programa.ArquivoDeConfiguracao, "grade");
            File.WriteAllText(Path.Combine(_programa.PastaSons, "gongo.wav"), "som");
        }

        public void Dispose()
        {
            PermitirGravacao();
            _raiz.Dispose();
        }

        [Fact]
        public void PastaComPermissaoEUsadaSemDeixarRastro()
        {
            PastaDeDados dados = Localizar();

            Assert.Equal(_programa.PastaBase, dados.Escolhida);
            Assert.Equal(_programa.PastaBase, dados.Preparar());
            Assert.Null(dados.Aviso);
            Assert.False(Directory.Exists(_alternativa.PastaBase));
            Assert.Equal(new[] { _programa.ArquivoDeConfiguracao }, Directory.GetFiles(_programa.PastaBase));
        }

        [Fact]
        public void SemPermissaoLevaAGradeEOsSons()
        {
            NegarGravacao();

            PastaDeDados dados = Localizar();
            Assert.Equal(_alternativa.PastaBase, dados.Escolhida);
            Assert.False(Directory.Exists(_alternativa.PastaBase));

            Assert.Equal(_alternativa.PastaBase, dados.Preparar());
            Assert.Equal("grade", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.Equal("som", File.ReadAllText(Path.Combine(_alternativa.PastaSons, "gongo.wav")));
            Assert.Equal("grade", File.ReadAllText(_programa.ArquivoDeConfiguracao));
            Assert.Contains(_alternativa.PastaBase, dados.Aviso);
        }

        [Fact]
        public void DaSegundaVezNaoCopiaMaisNada()
        {
            NegarGravacao();
            Localizar().Preparar();
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "grade alterada");
            File.Delete(Path.Combine(_alternativa.PastaSons, "gongo.wav"));

            Assert.Equal(_alternativa.PastaBase, Localizar().Preparar());

            Assert.Equal("grade alterada", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.False(File.Exists(Path.Combine(_alternativa.PastaSons, "gongo.wav")));
            Assert.Single(File.ReadAllLines(_alternativa.ArquivoDeOrigem));
        }

        [Fact]
        public void AbertoComoAdministradorContinuaNaMesmaGrade()
        {
            NegarGravacao();
            Localizar().Preparar();
            PermitirGravacao();

            Assert.Equal(_alternativa.PastaBase, Localizar().Escolhida);
        }

        [Fact]
        public void OutraCopiaDoProgramaNaoEPuxadaParaAAlternativa()
        {
            NegarGravacao();
            Localizar().Preparar();
            string outra = Path.Combine(_raiz.Caminho, "outra");
            Directory.CreateDirectory(outra);

            Assert.Equal(outra, PastaDeDados.Localizar(outra, _alternativa.PastaBase).Escolhida);
        }

        [Fact]
        public void NaoSobrescreveOQueJaEstaNaAlternativaEAvisa()
        {
            Directory.CreateDirectory(_alternativa.PastaBase);
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "de outra copia");
            NegarGravacao();

            PastaDeDados dados = Localizar();
            dados.Preparar();

            Assert.Equal("de outra copia", File.ReadAllText(_alternativa.ArquivoDeConfiguracao));
            Assert.Contains("não é usada", dados.Aviso);
        }

        [Fact]
        public void SemConseguirLevarAGradeContinuaLendoAOriginal()
        {
            NegarGravacao();

            // Um arquivo com o nome da pasta impede cria-la.
            Directory.CreateDirectory(Path.GetDirectoryName(_alternativa.PastaBase));
            File.WriteAllText(_alternativa.PastaBase, string.Empty);

            Assert.Equal(_programa.PastaBase, Localizar().Preparar());
        }

        /// <summary>Com a virtualizacao do UAC, a gravacao negada pareceria ter dado certo.</summary>
        [Fact]
        public void ExecutavelDeclaraONivelQueDesligaAVirtualizacao()
        {
            string executavel = File.ReadAllText(typeof(AplicativoNaBandeja).Assembly.Location);

            Assert.Contains("requestedExecutionLevel level=\"asInvoker\"", executavel);
        }

        private PastaDeDados Localizar()
        {
            return PastaDeDados.Localizar(_programa.PastaBase, _alternativa.PastaBase);
        }

        private void NegarGravacao()
        {
            MudarPermissao((seguranca, regra) => seguranca.AddAccessRule(regra));
        }

        private void PermitirGravacao()
        {
            MudarPermissao((seguranca, regra) => seguranca.RemoveAccessRule(regra));
        }

        private void MudarPermissao(Action<DirectorySecurity, FileSystemAccessRule> mudanca)
        {
            DirectorySecurity seguranca = Directory.GetAccessControl(_programa.PastaBase);
            mudanca(seguranca, new FileSystemAccessRule(
                WindowsIdentity.GetCurrent().User,
                FileSystemRights.CreateFiles | FileSystemRights.CreateDirectories,
                AccessControlType.Deny));
            Directory.SetAccessControl(_programa.PastaBase, seguranca);
        }
    }
}
