using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// O que um dia tem de diferente do molde: periodo e minutos do pre-final. Vale toda semana, ate voltar ao molde.
    /// </summary>
    internal static class AjusteDoDia
    {
        public static ConflitoDeHorario ProcurarConflito(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            TimeSpan inicio,
            TimeSpan fim)
        {
            return SobreposicaoDaGrade.Procurar(
                grade.Horarios,
                grade.Celulas,
                TrocarExcecao(grade, horarioId, dia, CriarExcecaoComPeriodo(grade, horarioId, dia, inicio, fim)),
                horarioId,
                dia);
        }

        public static GradeSemanal AlterarPeriodo(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            TimeSpan inicio,
            TimeSpan fim,
            DateTime agora)
        {
            ValidacaoDaGrade.ExigirCelula(grade, horarioId, dia);
            RegraDoCadeado.ExigirAberto(grade, horarioId, dia);
            return SubstituirExcecao(
                grade, horarioId, dia, CriarExcecaoComPeriodo(grade, horarioId, dia, inicio, fim), agora);
        }

        /// <summary>Quem chama ja conferiu a celula e o cadeado.</summary>
        /// <param name="minutos">Null volta a seguir o horario.</param>
        public static GradeSemanal AlterarMinutos(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            int? minutos,
            DateTime agora)
        {
            ExcecaoDeHorario nova = CriarExcecaoComMinutos(grade.ObterExcecao(horarioId, dia), horarioId, dia, minutos);
            return SubstituirExcecao(grade, horarioId, dia, nova, agora);
        }

        public static GradeSemanal VoltarAoMolde(GradeSemanal grade, int horarioId, DiaDaSemana dia, DateTime agora)
        {
            ValidacaoDaGrade.ExigirCelula(grade, horarioId, dia);
            RegraDoCadeado.ExigirAberto(grade, horarioId, dia);
            return grade.ObterExcecao(horarioId, dia) == null
                ? grade
                : SubstituirExcecao(grade, horarioId, dia, null, agora);
        }

        /// <summary>Devolve null quando nao sobra nada proprio para guardar.</summary>
        public static ExcecaoDeHorario RemoverMinutos(ExcecaoDeHorario excecao)
        {
            return excecao.PossuiPeriodo
                ? new ExcecaoDeHorario(excecao.HorarioId, excecao.Dia, excecao.Inicio, excecao.Fim)
                : null;
        }

        private static GradeSemanal SubstituirExcecao(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            ExcecaoDeHorario nova,
            DateTime agora)
        {
            List<ExcecaoDeHorario> excecoes = TrocarExcecao(grade, horarioId, dia, nova);
            ValidacaoDaGrade.RecusarConflito(grade.Horarios, grade.Celulas, excecoes, horarioId, dia);
            GradeSemanal alterada = new GradeSemanal(grade.Horarios, grade.Celulas, excecoes);
            ValidacaoDaGrade.ExigirMinutosNaDuracao(alterada.ObterHorarioDoDia(horarioId, dia), dia);
            return ExpiracaoDeCelula.AcompanharPeriodos(grade, alterada, agora);
        }

        /// <param name="nova">Null remove a excecao.</param>
        private static List<ExcecaoDeHorario> TrocarExcecao(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            ExcecaoDeHorario nova)
        {
            List<ExcecaoDeHorario> excecoes = grade.Excecoes
                .Where(excecao => excecao.HorarioId != horarioId || excecao.Dia != dia)
                .ToList();
            if (nova != null)
            {
                excecoes.Add(nova);
            }

            return excecoes;
        }

        /// <summary>Devolve null quando o resultado e igual ao molde: nao sobra nada proprio para guardar.</summary>
        private static ExcecaoDeHorario CriarExcecaoComPeriodo(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            TimeSpan inicio,
            TimeSpan fim)
        {
            Horario molde = grade.ObterHorario(horarioId);
            int? minutos = grade.ObterExcecao(horarioId, dia)?.MinutosPreFinal;
            if (inicio != molde.Inicio || fim != molde.Fim)
            {
                return new ExcecaoDeHorario(horarioId, dia, inicio, fim, minutos);
            }

            return minutos.HasValue ? new ExcecaoDeHorario(horarioId, dia, null, null, minutos) : null;
        }

        private static ExcecaoDeHorario CriarExcecaoComMinutos(
            ExcecaoDeHorario atual,
            int horarioId,
            DiaDaSemana dia,
            int? minutos)
        {
            return minutos.HasValue || (atual != null && atual.PossuiPeriodo)
                ? new ExcecaoDeHorario(horarioId, dia, atual?.Inicio, atual?.Fim, minutos)
                : null;
        }
    }
}
