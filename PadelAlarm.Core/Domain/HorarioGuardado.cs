using System;

namespace PadelAlarm.Core.Domain
{
    /// <summary>
    /// Periodo e minutos que a celula mostrava quando o cadeado foi fechado. Existe so enquanto ele esta fechado, e
    /// cobre sem apagar a ExcecaoDeHorario do dia, que volta a valer quando ele abre. Imutavel.
    /// </summary>
    public sealed class HorarioGuardado
    {
        public HorarioGuardado(TimeSpan inicio, TimeSpan fim, int minutosPreFinal)
        {
            Horario.ValidarPeriodo(inicio, fim);
            ConfiguracaoBip.ValidarMinutosPreFinal(minutosPreFinal);
            Inicio = inicio;
            Fim = fim;
            MinutosPreFinal = minutosPreFinal;
        }

        public TimeSpan Inicio { get; }

        /// <summary>Menor que o Inicio quando o horario termina no dia seguinte.</summary>
        public TimeSpan Fim { get; }

        public int MinutosPreFinal { get; }

        public bool TemOPeriodoDe(Horario horario)
        {
            return Inicio == horario.Inicio && Fim == horario.Fim;
        }

        public Horario AplicarAo(Horario molde)
        {
            return new Horario(molde.Id, Inicio, Fim, molde.PreFinalLigado, MinutosPreFinal, molde.FinalLigado);
        }
    }
}
