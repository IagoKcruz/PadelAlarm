using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Celula com cadeado fechado nunca muda; so abrir o cadeado a libera. Toda a regra mora aqui, e GradeService
    /// passa toda alteracao por Conferir: uma operacao nova que esqueca dos cadeados e recusada, sem gravar nada.
    /// </summary>
    internal static class RegraDoCadeado
    {
        public static void ExigirAberto(GradeSemanal grade, int horarioId, DiaDaSemana dia)
        {
            if (EstaFechado(grade, horarioId, dia))
            {
                throw new CelulaTravadaException(grade.ObterHorarioDoDia(horarioId, dia), new[] { dia });
            }
        }

        public static void ExigirTodosAbertos(GradeSemanal grade, int horarioId)
        {
            Horario horario = grade.ObterHorario(horarioId);
            List<DiaDaSemana> dias = Calendario.DiasDaSemana.Where(dia => EstaFechado(grade, horarioId, dia)).ToList();
            if (dias.Count > 0)
            {
                throw new CelulaTravadaException(horario, dias);
            }
        }

        /// <summary>Caminho das operacoes em lote: as travadas do escopo ficam de fora e sao contadas.</summary>
        public static GradeSemanal AlterarLivres(
            GradeSemanal grade,
            Func<CelulaGrade, bool> pertenceAoEscopo,
            Func<CelulaGrade, CelulaGrade> alteracao,
            out ResultadoDoLote resultado)
        {
            resultado = Contar(grade, pertenceAoEscopo);
            return resultado.Alteradas == 0
                ? grade
                : grade.ComCelulas(grade.Celulas.Select(celula => pertenceAoEscopo(celula) && !celula.CadeadoFechado
                    ? alteracao(celula)
                    : celula));
        }

        public static ResultadoDoLote Contar(GradeSemanal grade, Func<CelulaGrade, bool> pertenceAoEscopo)
        {
            List<CelulaGrade> escopo = grade.Celulas.Where(pertenceAoEscopo).ToList();
            int travadas = escopo.Count(celula => celula.CadeadoFechado);
            return new ResultadoDoLote(escopo.Count - travadas, travadas);
        }

        /// <summary>Lanca CelulaTravadaException se alguma travada de antes nao estiver identica na grade nova.</summary>
        /// <param name="aberta">A celula cujo cadeado esta sendo aberto, ou null.</param>
        public static void Conferir(GradeSemanal anterior, GradeSemanal nova, CelulaGrade aberta = null)
        {
            // Compara as instancias: celula e excecao sao imutaveis, e quem nao mexeu nelas devolve as mesmas.
            CelulaGrade mudada = anterior.Celulas.FirstOrDefault(celula => celula.CadeadoFechado
                && !ReferenceEquals(celula, aberta)
                && (!ReferenceEquals(celula, nova.ObterCelula(celula.HorarioId, celula.Dia))
                    || !ReferenceEquals(
                        anterior.ObterExcecao(celula.HorarioId, celula.Dia),
                        nova.ObterExcecao(celula.HorarioId, celula.Dia))));
            if (mudada != null)
            {
                ExigirAberto(anterior, mudada.HorarioId, mudada.Dia);
            }
        }

        /// <summary>A celula travada com tudo o que ela mostra, inclusive o que so herdava. O som nao e dela.</summary>
        public static CelulaGrade Fechar(
            ConfiguracaoBip padraoGlobal,
            GradeSemanal grade,
            CelulaGrade celula,
            DateTime agora)
        {
            Horario horario = grade.ObterHorarioDoDia(celula.HorarioId, celula.Dia);
            ConfiguracaoBip efetiva = CascataDeConfiguracao.Resolver(padraoGlobal, horario, celula, agora);
            return new CelulaGrade(
                celula.HorarioId,
                celula.Dia,
                efetiva.PreFinalLigado,
                efetiva.FinalLigado,
                true,
                guardado: new HorarioGuardado(horario.Inicio, horario.Fim, efetiva.MinutosPreFinal));
        }

        /// <summary>
        /// Desfaz a alteracao na hora: a celula volta a seguir o horario. Lanca HorarioSobrepostoException se o lugar
        /// dela estiver ocupado.
        /// </summary>
        public static GradeSemanal Abrir(GradeSemanal grade, CelulaGrade travada)
        {
            CelulaGrade aberta = new CelulaGrade(travada.HorarioId, travada.Dia);
            List<CelulaGrade> celulas = grade.Celulas
                .Select(celula => ReferenceEquals(celula, travada) ? aberta : celula)
                .ToList();

            // O periodo do dia volta a ser o do molde ou o proprio, e outro horario pode ter ocupado esse lugar.
            ValidacaoDaGrade.RecusarConflito(
                grade.Horarios, celulas, grade.Excecoes, travada.HorarioId, travada.Dia);
            return grade.ComCelulas(celulas);
        }

        /// <summary>
        /// Arquivo gravado antes de o cadeado guardar periodo e minutos: a travada fica com o que mostra agora.
        /// </summary>
        public static GradeSemanal CompletarTravadas(ConfiguracaoBip padraoGlobal, GradeSemanal grade)
        {
            // A validade so importa para celula aberta; travada nao vence, entao qualquer momento serve.
            return grade.Celulas.Any(EstaIncompleta)
                ? grade.ComCelulas(grade.Celulas.Select(celula => EstaIncompleta(celula)
                    ? Fechar(padraoGlobal, grade, celula, DateTime.MinValue)
                    : celula))
                : grade;
        }

        private static bool EstaIncompleta(CelulaGrade celula)
        {
            return celula.CadeadoFechado
                && (celula.Guardado == null || !celula.PreFinalLigado.HasValue || !celula.FinalLigado.HasValue);
        }

        private static bool EstaFechado(GradeSemanal grade, int horarioId, DiaDaSemana dia)
        {
            CelulaGrade celula = grade.ObterCelula(horarioId, dia);
            return celula != null && celula.CadeadoFechado;
        }
    }
}
