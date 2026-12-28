using System;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Um horario em uma data, com o periodo que vale naquele dia.</summary>
    public sealed class HorarioNaData
    {
        public HorarioNaData(int horarioId, DiaDaSemana dia, DateTime inicio, DateTime fim)
        {
            HorarioId = horarioId;
            Dia = dia;
            Inicio = inicio;
            Fim = fim;
        }

        public int HorarioId { get; }

        /// <summary>O dia em que comecou: depois da meia-noite ainda e a vespera.</summary>
        public DiaDaSemana Dia { get; }

        public DateTime Inicio { get; }

        public DateTime Fim { get; }
    }
}
