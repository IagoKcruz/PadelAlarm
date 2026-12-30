using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>O que toda alteracao da grade confere antes de gravar. Quem reprova lanca, e nada e gravado.</summary>
    internal static class ValidacaoDaGrade
    {
        public static void ExigirCelula(GradeSemanal grade, int horarioId, DiaDaSemana dia)
        {
            Horario horario = grade.ObterHorario(horarioId);
            if (grade.ObterCelula(horarioId, dia) == null)
            {
                throw new InvalidOperationException(Modelo.Preencher(Mensagens.HorarioNaoReplicado, horario));
            }
        }

        /// <summary>O conflito e descrito a partir do horario que esta sendo gravado.</summary>
        public static void RecusarConflito(
            IReadOnlyList<Horario> horarios,
            IReadOnlyList<CelulaGrade> celulas,
            IReadOnlyList<ExcecaoDeHorario> excecoes,
            int horarioId,
            DiaDaSemana? dia = null)
        {
            ConflitoDeHorario conflito = SobreposicaoDaGrade.Procurar(horarios, celulas, excecoes, horarioId, dia);
            if (conflito != null)
            {
                throw new HorarioSobrepostoException(conflito);
            }
        }

        /// <summary>
        /// Confere o molde e cada dia, porque um dia pode ter periodo mais curto ou minutos proprios. As travadas ficam de
        /// fora: a alteracao nao chega nelas.
        /// </summary>
        public static void ExigirMinutosNaDuracao(GradeSemanal grade, int horarioId)
        {
            ExigirMinutosNaDuracao(grade.ObterHorario(horarioId), null);
            IEnumerable<DiaDaSemana> diasProprios = grade.Excecoes
                .Where(excecao => excecao.HorarioId == horarioId)
                .Select(excecao => excecao.Dia);
            foreach (DiaDaSemana dia in diasProprios.Where(dia => !grade.ObterCelula(horarioId, dia).CadeadoFechado))
            {
                ExigirMinutosNaDuracao(grade.ObterHorarioDoDia(horarioId, dia), dia);
            }
        }

        public static void ExigirMinutosNaDuracao(Horario horario, DiaDaSemana? dia)
        {
            if (horario.MinutosPreFinal >= horario.Duracao.TotalMinutes)
            {
                throw new MinutosNaoCabemException(horario, dia);
            }
        }
    }
}
