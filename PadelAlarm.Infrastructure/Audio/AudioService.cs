using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Infrastructure.Audio
{
    public sealed class AudioService : IAudioService
    {
        private static readonly string[] ExtensoesDeSom = { ".wav", ".mp3", ".wma", ".m4a" };
        private static readonly TimeSpan LimiteParaEncerrar = TimeSpan.FromSeconds(5);

        private readonly CaminhosDoApp _caminhos;
        private readonly IRegistroDeBips _registro;
        private readonly ICoreAudio _coreAudio;
        private readonly IReprodutorDeSom _reprodutor;
        private readonly ControleDaMusica _musica;
        private readonly SemaphoreSlim _fila = new SemaphoreSlim(1, 1);
        private readonly CancellationTokenSource _encerramento = new CancellationTokenSource();
        private int _encerrado;

        public AudioService(CaminhosDoApp caminhos, IRegistroDeBips registro)
            : this(caminhos, registro, new CoreAudioDoWindows(), new ReprodutorWasapi(), new CronometroDoSistema())
        {
        }

        internal AudioService(
            CaminhosDoApp caminhos,
            IRegistroDeBips registro,
            ICoreAudio coreAudio,
            IReprodutorDeSom reprodutor,
            ICronometro cronometro)
        {
            _caminhos = caminhos;
            _registro = registro;
            _coreAudio = coreAudio;
            _reprodutor = reprodutor;
            _musica = new ControleDaMusica(coreAudio, cronometro, registro);
        }

        /// <summary>Para os testes acionarem sem esperar o temporizador.</summary>
        internal ControleDaMusica Musica
        {
            get { return _musica; }
        }

        public IReadOnlyList<DispositivoDeSaida> ListarDispositivos()
        {
            LancarSeEncerrado();
            try
            {
                return ExecutarEmMta(_coreAudio.ListarDispositivos);
            }
            catch (Exception excecao)
            {
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoListarDispositivos, excecao.Message));
                return Array.Empty<DispositivoDeSaida>();
            }
        }

        public IReadOnlyList<string> ListarSons()
        {
            if (!Directory.Exists(_caminhos.PastaSons))
            {
                return Array.Empty<string>();
            }

            return Directory.EnumerateFiles(_caminhos.PastaSons)
                .Where(arquivo => ExtensoesDeSom.Contains(Path.GetExtension(arquivo), StringComparer.OrdinalIgnoreCase))
                .Select(Path.GetFileName)
                .OrderBy(nome => nome, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public int? ObterVolumeDaMusica(string dispositivoMusicaId)
        {
            LancarSeEncerrado();
            return ExecutarEmMta(() => _musica.ObterVolume(dispositivoMusicaId));
        }

        public bool DefinirVolumeDaMusica(string dispositivoMusicaId, int volume)
        {
            LancarSeEncerrado();
            if (volume < 0 || volume > ConfiguracaoDeAudio.VolumeMaximo)
            {
                throw new ArgumentOutOfRangeException(nameof(volume), Mensagens.VolumeForaDoLimite);
            }

            return ExecutarEmMta(() => _musica.DefinirVolume(dispositivoMusicaId, volume));
        }

        public Task TocarBipAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            LancarSeEncerrado();
            if (configuracao == null)
            {
                throw new ArgumentNullException(nameof(configuracao));
            }

            // Task.Run leva para uma thread MTA, sem o contexto da UI. O cancelamento e tratado la dentro, na fila.
            return Task.Run(() => TocarNaVezAsync(som, configuracao, cancellationToken), CancellationToken.None);
        }

        public Task TestarSomAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            return TocarBipAsync(som, configuracao, cancellationToken);
        }

        /// <summary>Interrompe o bip em curso e espera a musica voltar ao volume configurado.</summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _encerrado, 1) != 0)
            {
                return;
            }

            ExecutarEmMta(() =>
            {
                _encerramento.Cancel();
                return _fila.Wait(LimiteParaEncerrar, CancellationToken.None);
            });

            // _fila e _encerramento ficam para o GC: chamadas ainda na fila precisam deles para sair canceladas.
            _musica.Dispose();
        }

        private async Task TocarNaVezAsync(
            string som,
            ConfiguracaoDeAudio configuracao,
            CancellationToken cancellationToken)
        {
            using (CancellationTokenSource vinculado =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _encerramento.Token))
            {
                await _fila.WaitAsync(vinculado.Token).ConfigureAwait(false);
                try
                {
                    await TocarComAlternativaAsync(LocalizarSom(som), configuracao, vinculado.Token)
                        .ConfigureAwait(false);
                }
                finally
                {
                    _fila.Release();
                }
            }
        }

        private async Task TocarComAlternativaAsync(
            string arquivo,
            ConfiguracaoDeAudio configuracao,
            CancellationToken cancellationToken)
        {
            string dispositivoBip = ResolverComRegistro(
                configuracao.DispositivoBipId, Mensagens.DispositivoDosBipsIndisponivel);
            try
            {
                await TocarNoDispositivoAsync(arquivo, dispositivoBip, configuracao, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception excecao) when (!(excecao is OperationCanceledException) && Sumiu(dispositivoBip))
            {
                _registro.RegistrarFalha(
                    Mensagens.DispositivoDosBipsSumiu);
                await TocarNoDispositivoAsync(
                    arquivo,
                    _coreAudio.ResolverDispositivo(null),
                    configuracao,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        private async Task TocarNoDispositivoAsync(
            string arquivo,
            string dispositivoBip,
            ConfiguracaoDeAudio configuracao,
            CancellationToken cancellationToken)
        {
            if (dispositivoBip == null)
            {
                throw new InvalidOperationException(Mensagens.NenhumDispositivoDeAudio);
            }

            string dispositivoMusica = ResolverComRegistro(
                configuracao.DispositivoMusicaId, Mensagens.DispositivoDaMusicaIndisponivel);
            using (IReproducaoDeSom reproducao = _reprodutor.Preparar(arquivo, dispositivoBip))
            {
                MaximizarSessaoDoApp(dispositivoBip);
                try
                {
                    if (dispositivoMusica == dispositivoBip)
                    {
                        int? volumeDeRetorno = configuracao.VolumeConhecido
                            ? configuracao.VolumeMusica
                            : _musica.ObterVolumeDeRetorno(dispositivoMusica);
                        if (volumeDeRetorno.HasValue)
                        {
                            await _musica.AbaixarAsync(dispositivoMusica, volumeDeRetorno.Value, cancellationToken)
                                .ConfigureAwait(false);
                        }
                    }

                    await reproducao.TocarAsync(cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    await _musica.RestaurarAsync(cancellationToken).ConfigureAwait(false);
                }
            }
        }

        private string LocalizarSom(string som)
        {
            if (string.IsNullOrWhiteSpace(som))
            {
                throw new ArgumentException(Mensagens.NenhumSomEscolhido, nameof(som));
            }

            if (som != Path.GetFileName(som))
            {
                throw new ArgumentException(Modelo.Preencher(Mensagens.SomForaDaPasta, som), nameof(som));
            }

            string arquivo = Path.Combine(_caminhos.PastaSons, som);
            if (!File.Exists(arquivo))
            {
                throw new FileNotFoundException(Modelo.Preencher(Mensagens.SomInexistente, som), arquivo);
            }

            return arquivo;
        }

        private string ResolverComRegistro(string dispositivoId, string modeloDaFalha)
        {
            string resolvido = _coreAudio.ResolverDispositivo(dispositivoId);
            if (!string.IsNullOrEmpty(dispositivoId)
                && !string.Equals(resolvido, dispositivoId, StringComparison.OrdinalIgnoreCase))
            {
                _registro.RegistrarFalha(Modelo.Preencher(modeloDaFalha, dispositivoId));
            }

            return resolvido;
        }

        private bool Sumiu(string dispositivo)
        {
            return dispositivo != null
                && !string.Equals(
                    _coreAudio.ResolverDispositivo(dispositivo),
                    dispositivo,
                    StringComparison.OrdinalIgnoreCase);
        }

        private void MaximizarSessaoDoApp(string dispositivo)
        {
            try
            {
                _coreAudio.MaximizarSessaoDoApp(dispositivo);
            }
            catch (Exception excecao)
            {
                // Um bip mais baixo ainda e melhor do que nenhum.
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.FalhaNoVolumeDoBip, excecao.Message));
            }
        }

        private void LancarSeEncerrado()
        {
            if (Volatile.Read(ref _encerrado) != 0)
            {
                throw new ObjectDisposedException(nameof(AudioService));
            }
        }

        /// <summary>A thread da UI e STA; os objetos COM de audio ficam todos em MTA.</summary>
        private static T ExecutarEmMta<T>(Func<T> acao)
        {
            return Thread.CurrentThread.GetApartmentState() == ApartmentState.MTA
                ? acao()
                : Task.Run(acao).GetAwaiter().GetResult();
        }
    }
}
