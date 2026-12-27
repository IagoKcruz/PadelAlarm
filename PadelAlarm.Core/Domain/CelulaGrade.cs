using System;

namespace PadelAlarm.Core.Domain
{
    /// <summary>Cruzamento de horario e dia (nivel 3). Imutavel; null nos bips significa herdar do horario.</summary>
    public sealed class CelulaGrade
    {
        public CelulaGrade(
            int horarioId,
            DiaDaSemana dia,
            bool? preFinalLigado = null,
            bool? finalLigado = null,
            bool cadeadoFechado = false,
            DateTime? expiraEm = null)
        {
            if (!Enum.IsDefined(typeof(DiaDaSemana), dia))
            {
                throw new ArgumentOutOfRangeException(nameof(dia));
            }

            HorarioId = horarioId;
            Dia = dia;
            PreFinalLigado = preFinalLigado;
            FinalLigado = finalLigado;
            CadeadoFechado = cadeadoFechado;
            ExpiraEm = cadeadoFechado || !PossuiAlteracao ? null : expiraEm;
        }

        public int HorarioId { get; }

        public DiaDaSemana Dia { get; }

        public bool? PreFinalLigado { get; }

        public bool? FinalLigado { get; }

        public bool CadeadoFechado { get; }

        /// <summary>Quando a alteracao temporaria perde o efeito. Sempre null com cadeado fechado ou sem alteracao.</summary>
        public DateTime? ExpiraEm { get; }

        public bool PossuiAlteracao
        {
            get { return PreFinalLigado.HasValue || FinalLigado.HasValue; }
        }
    }
}
