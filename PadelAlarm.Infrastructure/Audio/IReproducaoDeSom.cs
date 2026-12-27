using System;
using System.Threading;
using System.Threading.Tasks;

namespace PadelAlarm.Infrastructure.Audio
{
    internal interface IReproducaoDeSom : IDisposable
    {
        /// <summary>Termina quando o arquivo inteiro tocou.</summary>
        Task TocarAsync(CancellationToken cancellationToken);
    }
}
