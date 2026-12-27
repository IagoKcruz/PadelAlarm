using System;
using System.Threading;
using System.Threading.Tasks;

namespace PadelAlarm.Infrastructure.Audio
{
    internal interface ICronometro
    {
        /// <summary>Tempo monotonico: nao muda se alguem acertar o relogio do Windows.</summary>
        TimeSpan Decorrido { get; }

        Task EsperarAsync(TimeSpan duracao, CancellationToken cancellationToken);
    }
}
