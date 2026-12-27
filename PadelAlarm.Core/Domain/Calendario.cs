using System;
using System.Collections.Generic;

namespace PadelAlarm.Core.Domain
{
    public static class Calendario
    {
        public static IReadOnlyList<DiaDaSemana> DiasDaSemana { get; } = Array.AsReadOnly(new[]
        {
            DiaDaSemana.Segunda,
            DiaDaSemana.Terca,
            DiaDaSemana.Quarta,
            DiaDaSemana.Quinta,
            DiaDaSemana.Sexta,
            DiaDaSemana.Sabado,
            DiaDaSemana.Domingo
        });

        public static DiaDaSemana ObterDia(DateTime data)
        {
            return data.DayOfWeek == DayOfWeek.Sunday
                ? DiaDaSemana.Domingo
                : (DiaDaSemana)(int)data.DayOfWeek;
        }
    }
}
