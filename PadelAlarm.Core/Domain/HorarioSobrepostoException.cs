using System;

namespace PadelAlarm.Core.Domain
{
    public sealed class HorarioSobrepostoException : Exception
    {
        public HorarioSobrepostoException(Horario horario, Horario conflito)
            : base("O horario " + horario + " se sobrepoe ao horario " + conflito + ".")
        {
            Horario = horario;
            Conflito = conflito;
        }

        public Horario Horario { get; }

        public Horario Conflito { get; }
    }
}
