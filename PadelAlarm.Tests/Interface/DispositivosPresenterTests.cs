using System.IO;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class DispositivosPresenterTests
    {
        private readonly CenarioDaConfiguracaoGlobal _cenario = new CenarioDaConfiguracaoGlobal();

        private DispositivosPresenter Presenter
        {
            get { return _cenario.Presenter.Dispositivos; }
        }

        [Fact]
        public void OfereceAPadraoComONomeDelaEAsOutras()
        {
            Assert.Equal(
                new[] { Modelo("Alto-falantes (Bematech)"), "Alto-falantes (Bematech)", "Adaptador USB" },
                _cenario.View.SaidaDaMusica.Opcoes.Select(opcao => opcao.Texto));
            Assert.Null(_cenario.View.SaidaDaMusica.Opcoes[0].Valor);
            Assert.Equal(0, _cenario.View.SaidaDaMusica.Selecionada);
            Assert.Equal(0, _cenario.View.SaidaDoBip.Selecionada);
        }

        [Fact]
        public void CadaListaMudaSoASuaSaida()
        {
            Presenter.EscolherSaidaDoBip("usb");
            Assert.Null(_cenario.Audio.DispositivoMusicaId);
            Assert.Equal("usb", _cenario.Audio.DispositivoBipId);
            Assert.Empty(_cenario.Interface.Chamadas);

            Presenter.EscolherSaidaDaMusica("monitor");
            Assert.Equal("monitor", _cenario.Audio.DispositivoMusicaId);
            Assert.Equal("usb", _cenario.Audio.DispositivoBipId);
        }

        [Fact]
        public void SaidaNovaDaMusicaRecebeOVolumeDaBarrinha()
        {
            Presenter.EscolherSaidaDaMusica("usb");
            Assert.Equal(new[] { "volume 100" }, _cenario.Interface.Chamadas);
        }

        [Fact]
        public void VolumeQueNinguemEscolheuNaoVaiParaASaidaNova()
        {
            _cenario.Interface.Base.Configuracao.Alterar(
                atual => atual.ComAudio(ConfiguracaoDeAudio.CriarComVolumeDesconhecido()));
            Presenter.EscolherSaidaDaMusica("usb");
            Assert.Empty(_cenario.Interface.Chamadas);

            _cenario.MoverVolume(40);
            Presenter.EscolherSaidaDaMusica("monitor");
            Assert.Equal(new[] { "volume 40", "volume 40" }, _cenario.Interface.Chamadas);
        }

        [Fact]
        public void SeASaidaNaoFoiGravadaOVolumeNaoEAplicado()
        {
            _cenario.Interface.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            Presenter.EscolherSaidaDaMusica("usb");
            Assert.Empty(_cenario.Interface.Chamadas);
            Assert.Single(_cenario.Interface.Mensageiro.Mensagens);

            _cenario.Interface.Base.Repository.FalhaAoSalvar = null;
            _cenario.Interface.ModoEdicao.Desligar();
            Presenter.EscolherSaidaDaMusica("usb");
            Presenter.EscolherSaidaDoBip("usb");
            Assert.Null(_cenario.Audio.DispositivoMusicaId);
            Assert.Null(_cenario.Audio.DispositivoBipId);
            Assert.Empty(_cenario.Interface.Chamadas);
        }

        /// <summary>A padrao do Windows e o monitor: escolher o monitor pelo nome continua sendo a mesma saida.</summary>
        [Theory]
        [InlineData(null, null, false)]
        [InlineData(null, "monitor", false)]
        [InlineData("usb", "USB", false)]
        [InlineData("sumiu", "monitor", false)]
        [InlineData(null, "usb", true)]
        public void AvisaQuandoAMusicaNaoVaiAbaixar(string musica, string bip, bool alerta)
        {
            _cenario.Interface.Base.Configuracao.Alterar(
                atual => atual.ComAudio(new ConfiguracaoDeAudio(100, musica, bip)));
            _cenario.Presenter.Atualizar();

            Assert.Equal(alerta, _cenario.View.AlertaDasSaidas);
            Assert.Equal(alerta ? Textos.SaidasDiferentes : Textos.SaidasIguais, _cenario.View.EfeitoDasSaidas);
        }

        [Fact]
        public void SaidaDesplugadaContinuaEscolhidaEDizQueSumiu()
        {
            _cenario.Interface.Base.Configuracao.Alterar(
                atual => atual.ComAudio(new ConfiguracaoDeAudio(100, "sumiu")));
            _cenario.Presenter.Atualizar();

            Assert.Equal(
                Textos.SaidaDesconectada, CenarioDaConfiguracaoGlobal.ObterSelecionada(_cenario.View.SaidaDaMusica));
        }

        private static string Modelo(string nome)
        {
            return Core.Application.Modelo.Preencher(Textos.SaidaPadraoComNome, nome);
        }
    }
}
