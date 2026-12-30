using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Os bips gravados no proprio horario, que sao permanentes: em um horario ou em lote.</summary>
    internal static class BipsDosHorarios
    {
        /// <summary>So o horario muda: a celula que tem valor proprio continua com ele.</summary>
        public static GradeSemanal ConfigurarPreFinal(
            GradeSemanal grade,
            Horario horario,
            bool? preFinalLigado,
            int? minutosPreFinal)
        {
            Horario configurado = horario.ComBips(
                horario.FinalLigado,
                preFinalLigado ?? horario.PreFinalLigado,
                minutosPreFinal ?? horario.MinutosPreFinal);
            GradeSemanal nova = new GradeSemanal(
                MoldeDaSemana.TrocarHorario(grade, configurado), grade.Celulas, grade.Excecoes);
            ValidacaoDaGrade.ExigirMinutosNaDuracao(nova, horario.Id);
            return nova;
        }

        public static GradeSemanal RestaurarPadrao(GradeSemanal grade, int horarioId)
        {
            return new GradeSemanal(
                MoldeDaSemana.TrocarHorario(grade, grade.ObterHorario(horarioId).ComBips(null, null, null)),
                grade.Celulas,
                grade.Excecoes);
        }

        public static Func<int, bool> CriarEscopo(int horarioId, AlteracaoDeBip alteracao)
        {
            return id => alteracao.AplicarEmTodaAGrade || (alteracao.AplicarEmTodosOsDias && id == horarioId);
        }

        /// <summary>Dia ainda sem celula conta como alcancado: ele vai seguir o horario, que muda.</summary>
        public static ResultadoDoLote Contar(GradeSemanal grade, Func<int, bool> pertenceAoEscopo)
        {
            int travadas = RegraDoCadeado.Contar(grade, celula => pertenceAoEscopo(celula.HorarioId)).Travadas;
            int dias = grade.Horarios.Count(horario => pertenceAoEscopo(horario.Id)) * Calendario.DiasDaSemana.Count;
            return new ResultadoDoLote(dias - travadas, travadas);
        }

        /// <summary>
        /// Grava no horario, que e permanente, e tira do caminho o que as celulas dele tinham de proprio nos mesmos
        /// campos. As travadas ficam como estao, e com todas elas travadas nem o horario muda. O periodo proprio de cada
        /// dia nao muda.
        /// </summary>
        public static GradeSemanal Aplicar(
            GradeSemanal grade,
            AlteracaoDeBip alteracao,
            Func<int, bool> pertenceAoEscopo,
            out ResultadoDoLote resultado)
        {
            resultado = Contar(grade, pertenceAoEscopo);
            if (resultado.TudoTravado)
            {
                return grade;
            }

            IEnumerable<Horario> horarios = grade.Horarios.Select(horario => pertenceAoEscopo(horario.Id)
                ? horario.ComBips(
                    alteracao.FinalLigado ?? horario.FinalLigado,
                    alteracao.PreFinalLigado ?? horario.PreFinalLigado,
                    alteracao.MinutosPreFinal ?? horario.MinutosPreFinal)
                : horario);
            IEnumerable<CelulaGrade> celulas = RegraDoCadeado.AlterarLivres(
                grade,
                celula => pertenceAoEscopo(celula.HorarioId),
                celula => new CelulaGrade(
                    celula.HorarioId,
                    celula.Dia,
                    alteracao.PreFinalLigado.HasValue ? null : celula.PreFinalLigado,
                    alteracao.FinalLigado.HasValue ? null : celula.FinalLigado,
                    false,
                    celula.ExpiraEm),
                out _).Celulas;
            IEnumerable<ExcecaoDeHorario> excecoes = grade.Excecoes
                .Select(excecao => alteracao.MinutosPreFinal.HasValue
                    && pertenceAoEscopo(excecao.HorarioId)
                    && !grade.ObterCelula(excecao.HorarioId, excecao.Dia).CadeadoFechado
                    ? AjusteDoDia.RemoverMinutos(excecao)
                    : excecao)
                .Where(excecao => excecao != null);

            GradeSemanal nova = new GradeSemanal(horarios, celulas, excecoes);
            foreach (Horario horario in nova.Horarios.Where(horario => pertenceAoEscopo(horario.Id)))
            {
                ValidacaoDaGrade.ExigirMinutosNaDuracao(nova, horario.Id);
            }

            return nova;
        }
    }
}
