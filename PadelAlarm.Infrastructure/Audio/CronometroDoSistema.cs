using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace PadelAlarm.Infrastructure.Audio
{
    internal sealed class CronometroDoSistema : ICronometro
    {
        private readonly Stopwatch _relogio = Stopwatch.StartNew();

        public TimeSpan Decorrido
        {
            get { return _relogio.Elapsed; }
        }

        public Task EsperarAsync(TimeSpan duracao, CancellationToken cancellationToken)
        {
            return Task.Delay(duracao, cancellationToken);
        }
    }
}
