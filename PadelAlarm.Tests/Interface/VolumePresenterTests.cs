using System.IO;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class VolumePresenterTests
    {
        private readonly CenarioDaConfiguracaoGlobal _cenario = new CenarioDaConfiguracaoGlobal();

        [Fact]
        public void OChromeAcompanhaAoVivoEAGravacaoEUmaSo()
        {
            int gravacoes = _cenario.Gravacoes;
            _cenario.MoverVolume(60);
            _cenario.MoverVolume(40);
            Assert.Equal(new[] { "volume 60", "volume 40" }, _cenario.Interface.Chamadas);
            Assert.Equal("40%", _cenario.View.ValorDoVolume);
            Assert.True(_cenario.DoVolume.Contando);
            Assert.Equal(gravacoes, _cenario.Gravacoes);

            _cenario.DoVolume.Vencer();
            _cenario.DoVolume.Vencer();
            Assert.False(_cenario.DoVolume.Contando);
            Assert.Equal(gravacoes + 1, _cenario.Gravacoes);
            Assert.Equal(40, _cenario.Audio.VolumeMusica);
        }

        [Fact]
        public void OutraMudancaNaoDesfazABarrinhaAindaNaoGravada()
        {
            _cenario.MoverVolume(40);
            _cenario.Presenter.Atualizar();
            Assert.Equal(40, _cenario.View.Volume);
            Assert.Equal("40%", _cenario.View.ValorDoVolume);
        }

        [Fact]
        public void DizQuandoOChromeNaoEstaTocando()
        {
            _cenario.Interface.Audio.ChromeTocando = false;
            _cenario.MoverVolume(40);
            Assert.Equal(Textos.VolumeSemMusica, _cenario.View.SituacaoDoVolume);

            _cenario.Interface.Audio.ChromeTocando = true;
            _cenario.MoverVolume(41);
            Assert.Empty(_cenario.View.SituacaoDoVolume);
        }

        [Fact]
        public void SemOModoEdicaoABarrinhaVoltaEOChromeNaoMuda()
        {
            _cenario.Interface.ModoEdicao.Desligar();
            _cenario.MoverVolume(40);

            Assert.Equal(100, _cenario.View.Volume);
            Assert.False(_cenario.DoVolume.Contando);
            Assert.Empty(_cenario.Interface.Chamadas);
        }

        [Fact]
        public void FalhaAoGravarDevolveAMusicaEABarrinhaAoVolumeGravado()
        {
            _cenario.Interface.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            _cenario.MoverVolume(40);
            _cenario.DoVolume.Vencer();

            Assert.Single(_cenario.Interface.Mensageiro.Mensagens);
            Assert.Equal("volume 100", _cenario.Interface.Chamadas.Last());
            Assert.Equal(100, _cenario.View.Volume);
        }

        [Fact]
        public void FalhaComVolumeDesconhecidoNaoLevaOChromeA100()
        {
            DesconhecerVolume();
            _cenario.Interface.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            _cenario.MoverVolume(40);
            _cenario.DoVolume.Vencer();

            Assert.Equal(new[] { "volume 40" }, _cenario.Interface.Chamadas);
        }

        [Theory]
        [InlineData(40)]
        [InlineData(100)]
        public void ComVolumeDesconhecidoQualquerEscolhaEGravada(int volume)
        {
            DesconhecerVolume();
            int gravacoes = _cenario.Gravacoes;
            _cenario.MoverVolume(volume);
            _cenario.DoVolume.Vencer();

            Assert.Equal(gravacoes + 1, _cenario.Gravacoes);
            Assert.True(_cenario.Audio.VolumeConhecido);
            Assert.Equal(volume, _cenario.Audio.VolumeMusica);
        }

        [Fact]
        public void ComArquivoProtegidoValeSoEmMemoria()
        {
            _cenario.Interface.Protegido();
            int gravacoes = _cenario.Gravacoes;
            _cenario.MoverVolume(40);
            _cenario.DoVolume.Vencer();

            Assert.Empty(_cenario.Interface.Mensageiro.Mensagens);
            Assert.Equal(gravacoes, _cenario.Gravacoes);
            Assert.Equal(40, _cenario.Audio.VolumeMusica);
        }

        [Fact]
        public void AbrirAAbaAdotaOVolumeDoChromeAbertoDepois()
        {
            DesconhecerVolume();
            _cenario.Presenter.RecarregarListas();
            Assert.False(_cenario.Audio.VolumeConhecido);

            _cenario.Interface.Audio.VolumeDoChrome = 55;
            _cenario.Presenter.RecarregarListas();

            Assert.Equal(55, _cenario.View.Volume);
            Assert.Equal("55%", _cenario.View.ValorDoVolume);
            Assert.Empty(_cenario.Interface.Chamadas);
        }

        [Fact]
        public void AbrirAAbaNaoTrocaOVolumeAindaNaoGravadoPeloDoChrome()
        {
            DesconhecerVolume();
            _cenario.MoverVolume(40);
            _cenario.Interface.Audio.VolumeDoChrome = 55;
            _cenario.Presenter.RecarregarListas();

            Assert.Equal(40, _cenario.View.Volume);
            Assert.False(_cenario.Audio.VolumeConhecido);
        }

        /// <summary>O bip que comecou no meio do ajuste volta para o volume antigo se ninguem avisar de novo.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DepoisDeGravarOVolumeVaiDeNovoParaOChrome(bool protegido)
        {
            if (protegido)
            {
                _cenario.Interface.Protegido();
            }

            _cenario.MoverVolume(40);
            _cenario.DoVolume.Vencer();
            _cenario.DoVolume.Vencer();

            Assert.Equal(new[] { "volume 40", "volume 40" }, _cenario.Interface.Chamadas);
            Assert.False(_cenario.DoVolume.Contando);
        }

        private void DesconhecerVolume()
        {
            _cenario.Interface.Base.Configuracao.Alterar(
                atual => atual.ComAudio(ConfiguracaoDeAudio.CriarComVolumeDesconhecido()));
        }
    }
}
