using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Core.Domain
{
    /// <summary>A alteracao mudaria celula com cadeado fechado. Nada foi gravado.</summary>
    public sealed class CelulaTravadaException : InvalidOperationException
    {
        public CelulaTravadaException(Horario horario, IReadOnlyList<DiaDaSemana> dias)
            : base(Modelo.Preencher(Mensagens.CelulaTravada, horario))
        {
            Horario = horario;
            Dias = dias;
        }

        public Horario Horario { get; }

        /// <summary>Os dias em que o cadeado do horario esta fechado.</summary>
        public IReadOnlyList<DiaDaSemana> Dias { get; }
    }
}
