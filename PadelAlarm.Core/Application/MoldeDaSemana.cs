using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>A lista de horarios que serve de molde para a semana: cadastrar, mudar o periodo e remover.</summary>
    internal static class MoldeDaSemana
    {
        /// <param name="horarioId">O horario que mudaria de periodo, ou null para um horario novo.</param>
        public static ConflitoDeHorario ProcurarConflito(
            GradeSemanal grade,
            TimeSpan inicio,
            TimeSpan fim,
            int? horarioId)
        {
            if (horarioId.HasValue)
            {
                Horario alterado = grade.ObterHorario(horarioId.Value).ComPeriodo(inicio, fim);
                return SobreposicaoDaGrade.Procurar(
                    TrocarHorario(grade, alterado), grade.Celulas, grade.Excecoes, alterado.Id);
            }

            Horario novo = new Horario(ObterProximoId(grade), inicio, fim);
            return SobreposicaoDaGrade.Procurar(
                IncluirHorario(grade, novo), grade.Celulas, grade.Excecoes, novo.Id);
        }

        public static GradeSemanal Adicionar(GradeSemanal grade, TimeSpan inicio, TimeSpan fim, out Horario novo)
        {
            novo = new Horario(ObterProximoId(grade), inicio, fim);
            List<Horario> horarios = IncluirHorario(grade, novo);
            ValidacaoDaGrade.RecusarConflito(horarios, grade.Celulas, grade.Excecoes, novo.Id);
            return new GradeSemanal(horarios, grade.Celulas, grade.Excecoes);
        }

        public static GradeSemanal AlterarPeriodo(
            GradeSemanal grade,
            int horarioId,
            TimeSpan inicio,
            TimeSpan fim,
            DateTime agora)
        {
            Horario alterado = grade.ObterHorario(horarioId).ComPeriodo(inicio, fim);
            List<Horario> horarios = TrocarHorario(grade, alterado);
            ValidacaoDaGrade.RecusarConflito(horarios, grade.Celulas, grade.Excecoes, horarioId);
            GradeSemanal nova = new GradeSemanal(horarios, grade.Celulas, grade.Excecoes);
            ValidacaoDaGrade.ExigirMinutosNaDuracao(nova, horarioId);
            return ExpiracaoDeCelula.AcompanharPeriodos(grade, nova, agora);
        }

        public static GradeSemanal Remover(GradeSemanal grade, int horarioId)
        {
            RegraDoCadeado.ExigirTodosAbertos(grade, horarioId);
            return new GradeSemanal(
                grade.Horarios.Where(horario => horario.Id != horarioId),
                grade.Celulas.Where(celula => celula.HorarioId != horarioId),
                grade.Excecoes.Where(excecao => excecao.HorarioId != horarioId));
        }

        public static List<Horario> TrocarHorario(GradeSemanal grade, Horario alterado)
        {
            return grade.Horarios.Select(horario => horario.Id == alterado.Id ? alterado : horario).ToList();
        }

        private static List<Horario> IncluirHorario(GradeSemanal grade, Horario novo)
        {
            return grade.Horarios.Concat(new[] { novo }).ToList();
        }

        private static int ObterProximoId(GradeSemanal grade)
        {
            return grade.Horarios.Select(horario => horario.Id).DefaultIfEmpty(0).Max() + 1;
        }
    }
}
