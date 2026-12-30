using System.IO;
using System.Linq;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>O que envolve mais de um bloco.</summary>
    public class TelaDeConfiguracaoGlobalPresenterTests
    {
        private readonly CenarioDaConfiguracaoGlobal _cenario = new CenarioDaConfiguracaoGlobal();

        [Fact]
        public void DesligarOModoGravaOPendenteTravaEMostraOQueFicouValendo()
        {
            _cenario.View.Digitar(17);
            _cenario.MoverVolume(35);
            int travas = _cenario.View.Travas;
            int atualizacoes = _cenario.View.Atualizacoes;
            _cenario.Interface.ModoEdicao.Desligar();

            Assert.Equal(17, _cenario.Padrao.MinutosPreFinal);
            Assert.Equal(35, _cenario.Audio.VolumeMusica);
            Assert.Equal(travas + 1, _cenario.View.Travas);
            Assert.Equal(atualizacoes + 1, _cenario.View.Atualizacoes);
        }

        [Fact]
        public void LigarOModoSoDestrava()
        {
            _cenario.Interface.ModoEdicao.Desligar();
            int travas = _cenario.View.Travas;
            int atualizacoes = _cenario.View.Atualizacoes;
            _cenario.Interface.ModoEdicao.Ligar();

            Assert.Equal(travas + 1, _cenario.View.Travas);
            Assert.Equal(atualizacoes, _cenario.View.Atualizacoes);
        }

        [Fact]
        public void FalhaNosMinutosNaoImpedeAGravacaoDoVolume()
        {
            _cenario.Interface.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            _cenario.View.Digitar(17);
            _cenario.MoverVolume(35);

            Assert.Throws<IOException>(() => _cenario.Presenter.GravarPendencias());
            Assert.Equal("volume 100", _cenario.Interface.Chamadas.Last());
            Assert.False(_cenario.DosMinutos.Contando);
            Assert.False(_cenario.DoVolume.Contando);
        }

        [Fact]
        public void ProcurarDeNovoSoComOModoLigado()
        {
            _cenario.Interface.Audio.Sons.Add("sino.wav");
            _cenario.Interface.ModoEdicao.Desligar();
            _cenario.Presenter.ProcurarDeNovo();
            Assert.Equal(2, _cenario.View.SomFinal.Opcoes.Count);

            _cenario.Interface.ModoEdicao.Ligar();
            _cenario.Presenter.ProcurarDeNovo();
            Assert.Equal(3, _cenario.View.SomFinal.Opcoes.Count);
        }

        [Fact]
        public void FalhaAoLerAsListasMostraOMotivoEMantemATela()
        {
            _cenario.Interface.Audio.FalhaAoListar = new IOException("em uso");
            _cenario.Presenter.RecarregarListas();

            Assert.Single(_cenario.Interface.Mensageiro.Mensagens);
            Assert.Equal(3, _cenario.View.SaidaDaMusica.Opcoes.Count);
        }

        [Fact]
        public void DescartarParaOsTemporizadores()
        {
            _cenario.Presenter.Dispose();
            Assert.True(_cenario.DosMinutos.Descartado);
            Assert.True(_cenario.DoVolume.Descartado);
        }
    }
}
