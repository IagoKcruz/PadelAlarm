using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Leva o molde dos horarios marcados para os 7 dias, apagando o que cada dia tinha de proprio. Celula travada e
    /// horario nao marcado ficam como estao.
    /// </summary>
    internal static class ReplicacaoDoMolde
    {
        /// <summary>Lanca HorarioSobrepostoException se, em algum dia, o lugar do molde estiver ocupado.</summary>
        public static GradeSemanal Aplicar(
            GradeSemanal grade,
            IEnumerable<int> horarioIds,
            out AlcanceDaReplicacao alcance)
        {
            HashSet<int> marcados = new HashSet<int>(horarioIds.Select(id => grade.ObterHorario(id).Id));
            List<CelulaGrade> livres = marcados
                .SelectMany(id => Calendario.DiasDaSemana.Select(dia => new CelulaGrade(id, dia)))
                .Where(celula => !EstaTravada(grade, celula.HorarioId, celula.Dia))
                .ToList();
            bool apagaAjustes = livres.Any(celula => TemAjuste(grade, celula.HorarioId, celula.Dia));
            alcance = new AlcanceDaReplicacao(
                livres.Select(celula => celula.HorarioId).Distinct().Count(),
                livres.Select(celula => celula.Dia).Distinct().Count(),
                apagaAjustes,
                new ResultadoDoLote(
                    livres.Count, (marcados.Count * Calendario.DiasDaSemana.Count) - livres.Count));

            if (!apagaAjustes && livres.All(celula => grade.ObterCelula(celula.HorarioId, celula.Dia) != null))
            {
                return grade;
            }

            List<CelulaGrade> celulas = grade.Celulas
                .Where(celula => celula.CadeadoFechado || !marcados.Contains(celula.HorarioId))
                .Concat(livres)
                .ToList();
            List<ExcecaoDeHorario> excecoes = grade.Excecoes
                .Where(excecao => !marcados.Contains(excecao.HorarioId)
                    || EstaTravada(grade, excecao.HorarioId, excecao.Dia))
                .ToList();
            RecusarConflito(grade.Horarios, celulas, excecoes, marcados);
            return new GradeSemanal(grade.Horarios, celulas, excecoes);
        }

        private static void RecusarConflito(
            IReadOnlyList<Horario> horarios,
            IReadOnlyList<CelulaGrade> celulas,
            IReadOnlyList<ExcecaoDeHorario> excecoes,
            HashSet<int> marcados)
        {
            ConflitoDeHorario conflito = SobreposicaoDaGrade.Procurar(horarios, celulas, excecoes);
            if (conflito == null)
            {
                return;
            }

            // A mensagem comeca pelo horario que se quis replicar, e nao pelo que ja estava no lugar.
            throw new HorarioSobrepostoException(marcados.Contains(conflito.Horario.Id)
                ? conflito
                : SobreposicaoDaGrade.Procurar(horarios, celulas, excecoes, conflito.Conflito.Id));
        }

        private static bool EstaTravada(GradeSemanal grade, int horarioId, DiaDaSemana dia)
        {
            return grade.ObterCelula(horarioId, dia)?.CadeadoFechado == true;
        }

        private static bool TemAjuste(GradeSemanal grade, int horarioId, DiaDaSemana dia)
        {
            return grade.ObterCelula(horarioId, dia)?.PossuiAlteracao == true
                || grade.ObterExcecao(horarioId, dia) != null;
        }
    }
}
