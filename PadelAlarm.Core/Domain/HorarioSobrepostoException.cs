using System;

namespace PadelAlarm.Core.Domain
{
    public sealed class HorarioSobrepostoException : Exception
    {
        public HorarioSobrepostoException(ConflitoDeHorario detalhe)
            : base(detalhe.ToString())
        {
            Detalhe = detalhe;
        }

        public ConflitoDeHorario Detalhe { get; }

        public Horario Horario
        {
            get { return Detalhe.Horario; }
        }

        public Horario Conflito
        {
            get { return Detalhe.Conflito; }
        }
    }
}
