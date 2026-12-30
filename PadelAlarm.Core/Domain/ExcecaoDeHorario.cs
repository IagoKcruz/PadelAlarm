using System;

namespace PadelAlarm.Core.Domain
{
    /// <summary>
    /// O que um horario tem de proprio em um dia da semana. Imutavel; null significa seguir o molde.
    /// Fica fora da CelulaGrade porque vale ate "voltar ao molde", sem relacao com a virada do dia. Com o cadeado fechado
    /// quem vale e o HorarioGuardado; a excecao espera intacta e volta quando ele abre.
    /// </summary>
    public sealed class ExcecaoDeHorario
    {
        public ExcecaoDeHorario(
            int horarioId,
            DiaDaSemana dia,
            TimeSpan? inicio = null,
            TimeSpan? fim = null,
            int? minutosPreFinal = null)
        {
            if (!Enum.IsDefined(typeof(DiaDaSemana), dia))
            {
                throw new ArgumentOutOfRangeException(nameof(dia));
            }

            if (inicio.HasValue != fim.HasValue)
            {
                throw new ArgumentException(Mensagens.HorarioDoDiaIncompleto, nameof(fim));
            }

            if (!inicio.HasValue && !minutosPreFinal.HasValue)
            {
                throw new ArgumentException(Mensagens.ExcecaoDoDiaVazia);
            }

            if (inicio.HasValue)
            {
                Horario.ValidarPeriodo(inicio.Value, fim.Value);
            }

            if (minutosPreFinal.HasValue)
            {
                ConfiguracaoBip.ValidarMinutosPreFinal(minutosPreFinal.Value);
            }

            HorarioId = horarioId;
            Dia = dia;
            Inicio = inicio;
            Fim = fim;
            MinutosPreFinal = minutosPreFinal;
        }

        public int HorarioId { get; }

        public DiaDaSemana Dia { get; }

        /// <summary>Sempre preenchido junto com o Fim.</summary>
        public TimeSpan? Inicio { get; }

        /// <summary>Menor que o Inicio quando o horario termina no dia seguinte.</summary>
        public TimeSpan? Fim { get; }

        public int? MinutosPreFinal { get; }

        public bool PossuiPeriodo
        {
            get { return Inicio.HasValue; }
        }

        /// <summary>Horario efetivo do dia: o molde com o que este dia tem de proprio por cima.</summary>
        public Horario AplicarAo(Horario molde)
        {
            return new Horario(
                molde.Id,
                Inicio ?? molde.Inicio,
                Fim ?? molde.Fim,
                molde.PreFinalLigado,
                MinutosPreFinal ?? molde.MinutosPreFinal,
                molde.FinalLigado);
        }
    }
}
