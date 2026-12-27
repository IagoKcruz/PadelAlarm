using System;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Infrastructure.Audio;

namespace PadelAlarm.Tests.Audio
{
    /// <summary>O tempo so anda quando alguem espera, entao os fades rodam na hora.</summary>
    internal sealed class CronometroFalso : ICronometro
    {
        public TimeSpan Decorrido { get; private set; }

        public Action AoEsperar { get; set; }

        public Task EsperarAsync(TimeSpan duracao, CancellationToken cancellationToken)
        {
            Decorrido += duracao;
            AoEsperar?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }
}
