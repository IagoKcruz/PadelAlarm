using System;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Tests.Apoio
{
    public sealed class RelogioFalso : IRelogio
    {
        public RelogioFalso(DateTime agora)
        {
            Agora = agora;
        }

        public DateTime Agora { get; set; }
    }
}
