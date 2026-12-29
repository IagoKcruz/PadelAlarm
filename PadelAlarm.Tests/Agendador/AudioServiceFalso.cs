using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Tests.Agendador
{
    public sealed class AudioServiceFalso : IAudioService
    {
        public ConcurrentQueue<string> Tocados { get; } = new ConcurrentQueue<string>();

        /// <summary>Troca o comportamento do toque, para simular falha, demora ou travamento.</summary>
        public Func<CancellationToken, Task> AoTocar { get; set; } = token => Task.CompletedTask;

        public Task TocarBipAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            Tocados.Enqueue(som);
            return AoTocar(cancellationToken);
        }

        public Task TestarSomAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public IReadOnlyList<DispositivoDeSaida> ListarDispositivos()
        {
            return Array.Empty<DispositivoDeSaida>();
        }

        public IReadOnlyList<string> ListarSons()
        {
            return Array.Empty<string>();
        }

        public int? ObterVolumeDaMusica(string dispositivoMusicaId)
        {
            return null;
        }

        public bool DefinirVolumeDaMusica(string dispositivoMusicaId, int volume)
        {
            return false;
        }

        public void Dispose()
        {
        }
    }
}
