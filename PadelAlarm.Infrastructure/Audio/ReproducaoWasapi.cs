using System;
using System.Threading;
using System.Threading.Tasks;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using PadelAlarm.Core;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>Nunca use WasapiOut.Volume aqui: no NAudio 2.x ele altera o volume master do dispositivo.</summary>
    internal sealed class ReproducaoWasapi : IReproducaoDeSom
    {
        private const int LatenciaEmMilissegundos = 200;

        private static readonly TimeSpan IntervaloDeVerificacao = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan LimiteSemProgresso = TimeSpan.FromSeconds(10);

        private readonly FonteDeSom _fonte;
        private readonly MMDevice _dispositivo;
        private readonly WasapiOut _saida;

        public ReproducaoWasapi(string arquivo, string dispositivoId)
        {
            try
            {
                _fonte = new FonteDeSom(arquivo);
                _dispositivo = DispositivosNAudio.Abrir(dispositivoId);

                // Compartilhado: no modo exclusivo o volume por sessao nao funciona.
                _saida = new WasapiOut(_dispositivo, AudioClientShareMode.Shared, false, LatenciaEmMilissegundos);
                _saida.Init(_fonte.CriarProvedor(_saida.OutputWaveFormat));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public async Task TocarAsync(CancellationToken cancellationToken)
        {
            // Assincrono porque o evento vem da thread do WasapiOut, e o Dispose espera essa mesma thread terminar.
            TaskCompletionSource<bool> fim =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _saida.PlaybackStopped += (remetente, argumentos) =>
            {
                if (argumentos.Exception == null)
                {
                    fim.TrySetResult(true);
                }
                else
                {
                    fim.TrySetException(argumentos.Exception);
                }
            };

            cancellationToken.ThrowIfCancellationRequested();
            _saida.Play();

            // Um driver travado nunca dispararia o PlaybackStopped, e a musica ficaria muda esperando.
            long ultimaPosicao = -1;
            TimeSpan semProgresso = TimeSpan.Zero;
            while (await Task.WhenAny(fim.Task, Task.Delay(IntervaloDeVerificacao, cancellationToken))
                .ConfigureAwait(false) != fim.Task)
            {
                cancellationToken.ThrowIfCancellationRequested();

                long posicao = _fonte.Posicao;
                semProgresso = posicao == ultimaPosicao ? semProgresso + IntervaloDeVerificacao : TimeSpan.Zero;
                ultimaPosicao = posicao;
                if (semProgresso >= LimiteSemProgresso)
                {
                    throw new TimeoutException(Mensagens.DispositivoParouDeResponder);
                }
            }

            await fim.Task.ConfigureAwait(false);
        }

        public void Dispose()
        {
            _saida?.Dispose();
            _dispositivo?.Dispose();
            _fonte?.Dispose();
        }
    }
}
