using System;

namespace PadelAlarm.Core.Application
{
    public interface IRelogio
    {
        /// <summary>Hora local da maquina.</summary>
        DateTime Agora { get; }
    }
}
