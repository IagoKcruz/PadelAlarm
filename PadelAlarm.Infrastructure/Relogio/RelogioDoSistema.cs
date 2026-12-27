using System;
using System.Diagnostics;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Relogio
{
    public sealed class RelogioDoSistema : IRelogio
    {
        private static readonly TimeSpan ValidadeDoFuso = TimeSpan.FromMinutes(1);

        private readonly object _trava = new object();
        private readonly Stopwatch _desdeALeituraDoFuso = Stopwatch.StartNew();

        public DateTime Agora
        {
            get
            {
                AtualizarFuso();
                return DateTime.Now;
            }
        }

        private void AtualizarFuso()
        {
            lock (_trava)
            {
                if (_desdeALeituraDoFuso.Elapsed >= ValidadeDoFuso)
                {
                    // O .NET guarda o fuso ate o processo fechar; corrigir fuso ou horario de verao exigiria reabrir o app.
                    TimeZoneInfo.ClearCachedData();
                    _desdeALeituraDoFuso.Restart();
                }
            }
        }
    }
}
