using System;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class TelaDeConfiguracaoGlobalTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void BarrinhaAjustaAoVivoEGravaUmaVezAoSoltar()
        {
            int gravacoes = _cenario.Base.Repository.QuantidadeDeGravacoes;
            ComTela(tela =>
            {
                tela.MoverVolume(60);
                tela.MoverVolume(40);
                Assert.Equal(new[] { "volume 60", "volume 40" }, _cenario.Chamadas);
                Assert.Equal(gravacoes, _cenario.Base.Repository.QuantidadeDeGravacoes);

                tela.TentarGravarPendencias();
                tela.TentarGravarPendencias();
            });

            Assert.Equal(gravacoes + 1, _cenario.Base.Repository.QuantidadeDeGravacoes);
            Assert.Equal(40, _cenario.Base.Configuracao.Atual.Audio.VolumeMusica);
        }

        [Fact]
        public void AvisaQuantosHorariosNaoSeguemOPadrao()
        {
            _cenario.Base.Grade.AplicarBip(
                _cenario.Base.Primeiro, DiaDaSemana.Segunda, new AlteracaoDeBip(minutosPreFinal: 15, aplicarEmTodaAGrade: true));
            ComTela(tela =>
            {
                Assert.StartsWith("2 de 2 horários", tela.HorariosForaDoPreFinal);
                Assert.Empty(tela.HorariosForaDoFinal);

                _cenario.Base.Grade.RestaurarPadraoDoHorario(_cenario.Base.Primeiro);
                tela.Atualizar();
                Assert.StartsWith("1 de 2 horários", tela.HorariosForaDoPreFinal);
            });
        }

        [Fact]
        public void FalhaAoGravarDevolveOVolumeAnterior()
        {
            _cenario.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            ComTela(tela =>
            {
                tela.MoverVolume(40);
                tela.TentarGravarPendencias();
            });

            Assert.Single(_cenario.Mensageiro.Mensagens);
            Assert.Equal("volume 100", _cenario.Chamadas.Last());
        }

        /// <summary>100 e tambem o que a barrinha mostra sem ninguem ter escolhido: escolhido, precisa ser gravado.</summary>
        [Theory]
        [InlineData(40)]
        [InlineData(100)]
        public void ComVolumeDesconhecidoMexerNaBarrinhaGrava(int volume)
        {
            DesconhecerVolume();
            int gravacoes = _cenario.Base.Repository.QuantidadeDeGravacoes;
            ComTela(tela =>
            {
                tela.MoverVolume(volume);
                tela.TentarGravarPendencias();
            });

            Assert.Equal(gravacoes + 1, _cenario.Base.Repository.QuantidadeDeGravacoes);
            Assert.True(_cenario.Base.Repository.Gravada.Audio.VolumeConhecido);
            Assert.Equal(volume, _cenario.Base.Repository.Gravada.Audio.VolumeMusica);
        }

        [Fact]
        public void ComVolumeDesconhecidoAFalhaAoGravarNaoLevaOChromeA100()
        {
            DesconhecerVolume();
            _cenario.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            ComTela(tela =>
            {
                tela.MoverVolume(40);
                tela.TentarGravarPendencias();
            });

            Assert.Equal(new[] { "volume 40" }, _cenario.Chamadas);
        }

        [Fact]
        public void EscolherASaidaNaoTornaOVolumeConhecido()
        {
            ConfiguracaoDeAudio audio = ConfiguracaoDeAudio.CriarComVolumeDesconhecido().ComDispositivos("usb", "monitor");
            Assert.False(audio.VolumeConhecido);
            Assert.Equal("usb", audio.DispositivoMusicaId);
            Assert.Equal("monitor", audio.DispositivoBipId);
            audio = new ConfiguracaoDeAudio(35).ComDispositivos("usb", null);
            Assert.True(audio.VolumeConhecido);
            Assert.Equal(35, audio.VolumeMusica);
        }

        [Fact]
        public void ComArquivoProtegidoABarrinhaValeSoEmMemoria()
        {
            _cenario.Protegido();
            _cenario.Audio.VolumeDoChrome = 100;
            ComTela(tela =>
            {
                tela.MoverVolume(40);
                tela.TentarGravarPendencias();
                tela.TestarSomAsync(TipoBip.Final).GetAwaiter().GetResult();
            });

            Assert.Empty(_cenario.Mensageiro.Mensagens);
            Assert.Equal(new[] { "volume 40", "volume 40", "testar bip-duplo.wav" }, _cenario.Chamadas);
            Assert.Equal(40, _cenario.Base.Configuracao.Atual.Audio.VolumeMusica);
        }

        [Fact]
        public void ComArquivoProtegidoOTesteDevolveOVolumeQueOChromeTinha()
        {
            _cenario.Protegido();
            _cenario.Audio.VolumeDoChrome = 25;
            ComTela(tela => tela.TestarSomAsync(TipoBip.Final).GetAwaiter().GetResult());

            Assert.Equal(25, _cenario.Base.Configuracao.Atual.Audio.VolumeMusica);
            Assert.True(_cenario.Audio.AudioDoUltimoTeste.VolumeConhecido);
        }

        [Fact]
        public void ComArquivoProtegidoEChromeFechadoOTesteNaoSabeOVolume()
        {
            _cenario.Protegido();
            ComTela(tela => tela.TestarSomAsync(TipoBip.Final).GetAwaiter().GetResult());

            Assert.False(_cenario.Audio.AudioDoUltimoTeste.VolumeConhecido);
        }

        [Fact]
        public void TesteDeSomAusenteMostraMensagemClara()
        {
            _cenario.Audio.FalhaAoTestar = new FileNotFoundException("x", @"C:\PadelAlarm\sons\bip-duplo.wav");
            ComTela(tela => tela.TestarSomAsync(TipoBip.Final).GetAwaiter().GetResult());

            Assert.Equal(new[] { "testar bip-duplo.wav" }, _cenario.Chamadas);
            Assert.Contains(@"""bip-duplo.wav"" não está na pasta", Assert.Single(_cenario.Mensageiro.Mensagens));
        }

        [Fact]
        public void SomNovoEntraNasListasEAvisa()
        {
            _cenario.Seletor.Arquivo = @"E:\sino.wav";
            ComTela(tela =>
            {
                tela.AdicionarSomAsync().GetAwaiter().GetResult();
                Assert.Contains("sino.wav", tela.SituacaoDoSom);
            });

            Assert.Contains("sino.wav", _cenario.Audio.Sons);
            Assert.Empty(_cenario.Mensageiro.Mensagens);
        }

        [Fact]
        public void SomRecusadoMostraOMotivo()
        {
            _cenario.Seletor.Arquivo = @"E:\longo.wav";
            _cenario.CadastroDeSons.Recusa =
                ResultadoDoCadastroDeSom.Recusado(MotivoDaRecusaDeSom.DuracaoAcimaDoLimite, "Tem 40 segundos.");
            ComTela(tela => tela.AdicionarSomAsync().GetAwaiter().GetResult());

            Assert.Equal("Tem 40 segundos.", Assert.Single(_cenario.Mensageiro.Mensagens));
        }

        [Theory]
        [InlineData(0, AcaoParaNomeExistente.Renomear)]
        [InlineData(1, AcaoParaNomeExistente.Substituir)]
        [InlineData(null, null)]
        public void NomeRepetidoPerguntaOQueFazer(int? escolha, AcaoParaNomeExistente? esperada)
        {
            _cenario.Seletor.Arquivo = @"E:\bip-duplo.wav";
            _cenario.Mensageiro.Escolha = escolha;
            ComTela(tela => tela.AdicionarSomAsync().GetAwaiter().GetResult());

            Assert.Equal("Guardar como bip-duplo (2).wav", _cenario.Mensageiro.Opcoes[0]);
            Assert.Equal(AcaoParaNomeExistente.Perguntar, _cenario.CadastroDeSons.Acoes[0]);
            Assert.Equal(
                esperada.HasValue ? new[] { esperada.Value } : Array.Empty<AcaoParaNomeExistente>(),
                _cenario.CadastroDeSons.Acoes.Skip(1));
        }

        private void DesconhecerVolume()
        {
            _cenario.Base.Configuracao.Alterar(
                atual => atual.ComAudio(ConfiguracaoDeAudio.CriarComVolumeDesconhecido()));
        }

        private void ComTela(System.Action<TelaDeConfiguracaoGlobal> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeConfiguracaoGlobal tela = _cenario.CriarTelaDeConfiguracao())
                {
                    acao(tela);
                }
            });
        }
    }
}
