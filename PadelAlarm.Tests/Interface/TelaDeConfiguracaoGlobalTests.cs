using System.IO;
using System.Linq;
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

        [Fact]
        public void TesteDeSomAusenteMostraMensagemClara()
        {
            _cenario.Audio.FalhaAoTestar = new FileNotFoundException("x", @"C:\PadelAlarm\sons\bip-duplo.wav");
            ComTela(tela => tela.TestarSomAsync(TipoBip.Final).GetAwaiter().GetResult());

            Assert.Equal(new[] { "testar bip-duplo.wav" }, _cenario.Chamadas);
            Assert.Contains(@"""bip-duplo.wav"" não está na pasta", Assert.Single(_cenario.Mensageiro.Mensagens));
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
