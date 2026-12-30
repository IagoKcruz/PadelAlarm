using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Audio;
using Xunit;

namespace PadelAlarm.Tests.Audio
{
    public sealed class AudioServiceTests : IDisposable
    {
        private const string Som = "bip.wav";

        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly CoreAudioFalso _coreAudio = new CoreAudioFalso();
        private readonly ReprodutorFalso _reprodutor = new ReprodutorFalso();
        private readonly CronometroFalso _cronometro = new CronometroFalso();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();
        private readonly AudioService _audio;

        public AudioServiceTests()
        {
            _pasta.CriarArquivo(Som);
            _audio = new AudioService(
                new CaminhosDoApp(_pasta.Base), _registro, _coreAudio, _reprodutor, _cronometro);
        }

        public void Dispose()
        {
            _audio.Dispose();
            _pasta.Dispose();
        }

        [Fact]
        public async Task MesmoDispositivoAbaixaTodasAsSessoesETocaNoSilencio()
        {
            SessaoFalsa primeira = CriarSessao(0.6f);
            SessaoFalsa segunda = CriarSessao(0.9f);
            TimeSpan inicioDoSom = TimeSpan.Zero;
            float[] volumesNoBip = null;
            _reprodutor.AoTocar = token =>
            {
                inicioDoSom = _cronometro.Decorrido;
                volumesNoBip = new[] { primeira.Volume, segunda.Volume };
                return Task.CompletedTask;
            };

            await Tocar(new ConfiguracaoDeAudio(60));

            Assert.Equal(new[] { 0f, 0f }, volumesNoBip);
            Assert.Equal(TimeSpan.FromMilliseconds(400), inicioDoSom);
            Assert.Equal(TimeSpan.FromMilliseconds(1600), _cronometro.Decorrido);
            Assert.Equal(0.6f, primeira.Volume);
            Assert.Equal(0.6f, segunda.Volume);
            Assert.Equal(0, primeira.Abertas);
            Assert.Equal(CoreAudioFalso.Padrao, Assert.Single(_coreAudio.Maximizados));
            Assert.Equal(1, _reprodutor.ReproducoesLiberadas);
        }

        [Fact]
        public async Task VolumeDesconhecidoSemChromeNaoDeixaNadaParaAplicarDepois()
        {
            await Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());
            SessaoFalsa aberta = CriarSessao(0.2f);
            _audio.Musica.AplicarVolumePendente();

            Assert.Empty(aberta.Historico);
            Assert.Equal(1, _reprodutor.ReproducoesLiberadas);
        }

        [Fact]
        public async Task VolumeDesconhecidoAbaixaEDevolveOVolumeEmQueOChromeEstava()
        {
            SessaoFalsa sessao = CriarSessao(0.2f);
            float volumeNoBip = -1;
            _reprodutor.AoTocar = token =>
            {
                volumeNoBip = sessao.Volume;
                return Task.CompletedTask;
            };

            await Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());
            Assert.Equal(0f, volumeNoBip);
            Assert.Equal(0.2f, sessao.Volume);
            Assert.Equal(0.2f, sessao.Historico.Max());

            // Lido de novo a cada bip: vale o que alguem mudou no Windows entre um e outro.
            sessao.Volume = 0.5f;
            await Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());
            Assert.Equal(0f, volumeNoBip);
            Assert.Equal(0.5f, sessao.Volume);
        }

        [Fact]
        public async Task VolumeDesconhecidoComSaidasDiferentesNaoMexeNoChrome()
        {
            SessaoFalsa sessao = CriarSessao(0.2f);

            await Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido(null, CoreAudioFalso.Usb));

            Assert.Empty(sessao.Historico);
        }

        [Fact]
        public async Task VolumeDesconhecidoVoltaMesmoSeOSomFalharOuForCancelado()
        {
            SessaoFalsa sessao = CriarSessao(0.2f);
            foreach (Exception falha in new Exception[] { new InvalidOperationException(), new OperationCanceledException() })
            {
                sessao.Historico.Clear();
                _reprodutor.AoTocar = token => throw falha;

                await Assert.ThrowsAsync(
                    falha.GetType(), () => Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido()));

                Assert.Contains(0f, sessao.Historico);
                Assert.Equal(0.2f, sessao.Volume);
            }
        }

        /// <summary>O Chrome reabre em 0, e o bip seguinte nao pode tomar esse 0 pelo volume da musica.</summary>
        [Fact]
        public async Task VolumeDesconhecidoComChromeReabertoMudoVoltaAoDeAntes()
        {
            CriarSessao(0.7f);
            _reprodutor.AoTocar = token =>
            {
                _coreAudio.Sessoes[CoreAudioFalso.Padrao].Clear();
                return Task.CompletedTask;
            };
            await Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());

            SessaoFalsa reaberta = CriarSessao(0f);
            _reprodutor.AoTocar = token => Task.CompletedTask;
            await Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());

            Assert.Equal(0.7f, reaberta.Volume);
        }

        /// <summary>O PC que desligou no meio de um bip deixa o Chrome mudo, e nao ha volume gravado para recuperar.</summary>
        [Theory]
        [InlineData(0f, 0.3f)]
        [InlineData(0.05f, 0.3f)]
        [InlineData(0.06f, 0.06f)]
        public async Task VolumeDesconhecidoComChromeQuaseMudoVoltaAudivel(float encontrado, float esperado)
        {
            SessaoFalsa sessao = CriarSessao(encontrado);

            await Tocar(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());

            Assert.Equal(esperado, sessao.Volume);
        }

        [Fact]
        public async Task FadeDesceESobeSemSaltos()
        {
            SessaoFalsa sessao = CriarSessao(1f);

            await Tocar(new ConfiguracaoDeAudio(100));

            int silencio = sessao.Historico.IndexOf(0f);
            Assert.Equal(sessao.Historico.Take(silencio + 1).OrderByDescending(v => v), sessao.Historico.Take(silencio + 1));
            Assert.Equal(sessao.Historico.Skip(silencio).OrderBy(v => v), sessao.Historico.Skip(silencio));
            Assert.True(sessao.Historico.Zip(sessao.Historico.Skip(1), (a, b) => Math.Abs(a - b)).Max() < 0.06f);
        }

        [Fact]
        public async Task MusicaVoltaParaOVolumeConfiguradoENaoParaOLido()
        {
            SessaoFalsa sessao = CriarSessao(0f);

            await Tocar(new ConfiguracaoDeAudio(80));

            Assert.Equal(0.8f, sessao.Volume);
        }

        [Fact]
        public async Task DispositivosDiferentesNaoMexemNoChrome()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);

            await Tocar(new ConfiguracaoDeAudio(50, null, CoreAudioFalso.Usb));

            Assert.Empty(sessao.Historico);
            Assert.Equal(CoreAudioFalso.Usb, Assert.Single(_reprodutor.Dispositivos));
        }

        [Fact]
        public async Task PadraoEIdExplicitoDoMesmoDispositivoFazemDucking()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);

            await Tocar(new ConfiguracaoDeAudio(50, null, CoreAudioFalso.Padrao));

            Assert.Contains(0f, sessao.Historico);
        }

        [Fact]
        public async Task SemChromeOBipTocaSemEsperarFade()
        {
            await Tocar(new ConfiguracaoDeAudio());

            Assert.Single(_reprodutor.Dispositivos);
            Assert.Equal(TimeSpan.Zero, _cronometro.Decorrido);
            Assert.Empty(_registro.Falhas);
        }

        [Fact]
        public async Task DispositivoDoBipDesconectadoCaiParaOPadraoComDuckingELog()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            _coreAudio.Ativos.Remove(CoreAudioFalso.Usb);

            await Tocar(new ConfiguracaoDeAudio(70, null, CoreAudioFalso.Usb));

            Assert.Equal(CoreAudioFalso.Padrao, Assert.Single(_reprodutor.Dispositivos));
            Assert.Contains(0f, sessao.Historico);
            Assert.Equal(0.7f, sessao.Volume);
            Assert.Single(_registro.Falhas);
        }

        [Fact]
        public async Task DispositivoQueSomeDuranteOBipTocaDeNovoNoPadrao()
        {
            _reprodutor.AoTocar = token =>
            {
                if (_coreAudio.Ativos.Remove(CoreAudioFalso.Usb))
                {
                    throw new InvalidOperationException("dispositivo invalidado");
                }

                return Task.CompletedTask;
            };

            await Tocar(new ConfiguracaoDeAudio(70, null, CoreAudioFalso.Usb));

            Assert.Equal(new[] { CoreAudioFalso.Usb, CoreAudioFalso.Padrao }, _reprodutor.Dispositivos);
            Assert.Single(_registro.Falhas);
            Assert.Equal(2, _reprodutor.ReproducoesLiberadas);
        }

        [Fact]
        public async Task SemNenhumaSaidaLancaExcecao()
        {
            _coreAudio.Ativos.Clear();

            await Assert.ThrowsAsync<InvalidOperationException>(() => Tocar(new ConfiguracaoDeAudio()));
        }

        [Fact]
        public async Task SomInvalidoNemChegaAAbaixarAMusica()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            _reprodutor.FalhaAoPreparar = new InvalidDataException();

            await Assert.ThrowsAsync<InvalidDataException>(() => Tocar(new ConfiguracaoDeAudio(70)));

            Assert.Empty(sessao.Historico);
        }

        [Theory]
        [InlineData("nao-existe.wav", typeof(FileNotFoundException))]
        [InlineData("", typeof(ArgumentException))]
        [InlineData(null, typeof(ArgumentException))]
        [InlineData(@"..\config.json", typeof(ArgumentException))]
        public async Task NomeDeSomInvalidoLancaExcecaoELiberaAFila(string som, Type excecao)
        {
            await Assert.ThrowsAsync(
                excecao, () => _audio.TocarBipAsync(som, new ConfiguracaoDeAudio(), CancellationToken.None));

            await Tocar(new ConfiguracaoDeAudio());
            Assert.Single(_reprodutor.Dispositivos);
        }

        [Fact]
        public async Task FalhaNoMeioDoSomRestauraAMusica()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            _reprodutor.AoTocar = token => throw new InvalidOperationException();

            await Assert.ThrowsAsync<InvalidOperationException>(() => Tocar(new ConfiguracaoDeAudio(70)));

            Assert.Equal(0.7f, sessao.Volume);
            Assert.Equal(1, _reprodutor.ReproducoesLiberadas);
        }

        [Fact]
        public async Task CancelarDuranteOSomRestauraAMusicaSemFade()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            using (CancellationTokenSource cancelamento = new CancellationTokenSource())
            {
                _reprodutor.AoTocar = token =>
                {
                    cancelamento.Cancel();
                    token.ThrowIfCancellationRequested();
                    return Task.CompletedTask;
                };

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => _audio.TocarBipAsync(Som, new ConfiguracaoDeAudio(70), cancelamento.Token));
            }

            Assert.Equal(0.7f, sessao.Volume);
            Assert.Equal(0f, sessao.Historico[sessao.Historico.Count - 2]);
        }

        [Fact]
        public async Task CancelarDuranteOFadeOutRestauraAMusica()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            using (CancellationTokenSource cancelamento = new CancellationTokenSource())
            {
                _cronometro.AoEsperar = () =>
                {
                    if (_cronometro.Decorrido >= TimeSpan.FromMilliseconds(200))
                    {
                        cancelamento.Cancel();
                    }
                };

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => _audio.TocarBipAsync(Som, new ConfiguracaoDeAudio(70), cancelamento.Token));
            }

            Assert.True(sessao.Historico.Min() < 0.7f);
            Assert.Equal(0.7f, sessao.Volume);
        }

        [Fact]
        public async Task ChamadasSimultaneasTocamUmaDeCadaVez()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            int tocando = 0;
            int maximo = 0;
            _reprodutor.AoTocar = async token =>
            {
                maximo = Math.Max(maximo, Interlocked.Increment(ref tocando));
                await Task.Delay(10, token);
                Interlocked.Decrement(ref tocando);
            };

            await Task.WhenAll(Enumerable.Range(0, 5).Select(i => Tocar(new ConfiguracaoDeAudio(70))));

            Assert.Equal(1, maximo);
            Assert.Equal(5, _reprodutor.Dispositivos.Count);
            Assert.Equal(0.7f, sessao.Volume);
        }

        [Fact]
        public async Task BarrinhaDuranteOBipSoValeNoFadeIn()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            float volumeNoBip = -1;
            int? lidoNoBip = null;
            _reprodutor.AoTocar = token =>
            {
                lidoNoBip = _audio.ObterVolumeDaMusica(null);
                Assert.True(_audio.DefinirVolumeDaMusica(null, 30));
                volumeNoBip = sessao.Volume;
                return Task.CompletedTask;
            };

            await Tocar(new ConfiguracaoDeAudio(70));

            Assert.Equal(70, lidoNoBip);
            Assert.Equal(0f, volumeNoBip);
            Assert.Equal(0.3f, sessao.Volume);
        }

        [Fact]
        public async Task ChromeFechadoDuranteOBipRecuperaOVolumeQuandoReabre()
        {
            CriarSessao(0.7f);
            _reprodutor.AoTocar = token =>
            {
                _coreAudio.Sessoes[CoreAudioFalso.Padrao].Clear();
                return Task.CompletedTask;
            };
            await Tocar(new ConfiguracaoDeAudio(70));

            SessaoFalsa reaberta = CriarSessao(0f);
            _audio.Musica.AplicarVolumePendente();

            Assert.Equal(0.7f, reaberta.Volume);
        }

        [Fact]
        public async Task SessaoMortaNaoImpedeAsOutras()
        {
            CriarSessao(0.7f).Morta = true;
            SessaoFalsa viva = CriarSessao(0.7f);

            await Tocar(new ConfiguracaoDeAudio(70));

            Assert.Contains(0f, viva.Historico);
            Assert.Equal(0.7f, viva.Volume);
        }

        [Fact]
        public async Task FalhaNoControleDeVolumeNaoImpedeOBip()
        {
            _coreAudio.FalhaAoAbrirSessoes = new InvalidOperationException("sessoes");
            _coreAudio.FalhaAoMaximizar = new InvalidOperationException("maximizar");

            await Tocar(new ConfiguracaoDeAudio());

            Assert.Single(_reprodutor.Dispositivos);
            Assert.NotEmpty(_registro.Falhas);
        }

        [Fact]
        public async Task EncerrarNoMeioDoBipRestauraAMusica()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);
            TaskCompletionSource<bool> comecou = new TaskCompletionSource<bool>();
            _reprodutor.AoTocar = token =>
            {
                comecou.SetResult(true);
                return Task.Delay(Timeout.Infinite, token);
            };
            Task bip = Tocar(new ConfiguracaoDeAudio(70));
            await comecou.Task;

            _audio.Dispose();

            Assert.Equal(0.7f, sessao.Volume);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => bip);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => Tocar(new ConfiguracaoDeAudio()));
        }

        [Fact]
        public async Task TestarSomSeComportaComoOBipReal()
        {
            SessaoFalsa sessao = CriarSessao(0.7f);

            await _audio.TestarSomAsync(Som, new ConfiguracaoDeAudio(70), CancellationToken.None);

            Assert.Contains(0f, sessao.Historico);
            Assert.Equal(0.7f, sessao.Volume);
        }

        [Fact]
        public void VolumeDaMusicaSemChrome()
        {
            Assert.Null(_audio.ObterVolumeDaMusica(null));
            Assert.False(_audio.DefinirVolumeDaMusica(null, 40));

            SessaoFalsa sessao = CriarSessao(1f);
            _audio.Musica.AplicarVolumePendente();

            Assert.Equal(0.4f, sessao.Volume);
            Assert.Equal(40, _audio.ObterVolumeDaMusica(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => _audio.DefinirVolumeDaMusica(null, 101));
        }

        [Fact]
        public void VolumeDaMusicaChamadoDeThreadSta()
        {
            SessaoFalsa sessao = CriarSessao(1f);
            Thread thread = new Thread(() => _audio.DefinirVolumeDaMusica(null, 40));
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();

            Assert.True(thread.Join(TimeSpan.FromSeconds(10)));
            Assert.Equal(0.4f, sessao.Volume);
        }

        [Fact]
        public void ListarSonsTrazSoArquivosDeAudioEmOrdem()
        {
            _pasta.CriarArquivo("leia-me.txt");
            _pasta.CriarArquivo("Apito.MP3");

            Assert.Equal(new[] { "Apito.MP3", Som }, _audio.ListarSons());
        }

        [Fact]
        public void ListarSonsSemPastaDevolveVazio()
        {
            Directory.Delete(_pasta.Sons, true);

            Assert.Empty(_audio.ListarSons());
        }

        private Task Tocar(ConfiguracaoDeAudio configuracao)
        {
            return _audio.TocarBipAsync(Som, configuracao, CancellationToken.None);
        }

        private SessaoFalsa CriarSessao(float volume)
        {
            SessaoFalsa sessao = new SessaoFalsa(volume);
            _coreAudio.Sessoes[CoreAudioFalso.Padrao].Add(sessao);
            return sessao;
        }
    }
}
