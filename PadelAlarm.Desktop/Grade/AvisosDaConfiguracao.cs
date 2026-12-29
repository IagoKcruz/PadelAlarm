using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Situacoes em que um bip configurado nao vai tocar, e que os services aceitam sem reclamar.</summary>
    internal static class AvisosDaConfiguracao
    {
        private const int MaximoDeHorariosListados = 4;

        public static bool PreFinalNaoCabe(Horario horario, ConfiguracaoBip efetiva)
        {
            return efetiva.PreFinalLigado && efetiva.MinutosPreFinal >= horario.Duracao.TotalMinutes;
        }

        public static IReadOnlyList<string> Obter(
            ConfiguracaoDoApp configuracao,
            IReadOnlyList<string> sons,
            string pastaSons,
            DateTime agora,
            string avisoDeLeitura = null,
            string avisoDaPasta = null)
        {
            List<string> avisos = new List<string>();
            if (avisoDaPasta != null)
            {
                avisos.Add(avisoDaPasta);
            }

            if (avisoDeLeitura != null && configuracao.Grade.Horarios.Count == 0)
            {
                avisos.Add(avisoDeLeitura);
            }

            AdicionarHorariosSemDias(avisos, configuracao.Grade);
            AdicionarSomAusente(avisos, "pré-final", configuracao.PadraoGlobal.SomPreFinal, sons, pastaSons);
            AdicionarSomAusente(avisos, "final", configuracao.PadraoGlobal.SomFinal, sons, pastaSons);
            AdicionarPreFinalQueNaoCabe(avisos, configuracao, agora);
            return avisos;
        }

        private static void AdicionarHorariosSemDias(List<string> avisos, GradeSemanal grade)
        {
            int quantidade = grade.Horarios
                .Count(horario => Calendario.DiasDaSemana.Any(dia => grade.ObterCelula(horario.Id, dia) == null));
            if (quantidade > 0)
            {
                avisos.Add((quantidade == 1 ? "1 horário ainda não toca" : quantidade + " horários ainda não tocam")
                    + ": clique em \"Configurar para os dias da semana\", na aba Cadastro de horários.");
            }
        }

        private static void AdicionarSomAusente(
            List<string> avisos,
            string bip,
            string som,
            IReadOnlyList<string> sons,
            string pastaSons)
        {
            if (string.IsNullOrEmpty(som))
            {
                avisos.Add("O bip " + bip + " não vai tocar: nenhum som foi escolhido.");
            }
            else if (!sons.Contains(som, StringComparer.OrdinalIgnoreCase))
            {
                avisos.Add("O bip " + bip + " não vai tocar: o arquivo " + som + " não está em " + pastaSons + ".");
            }
        }

        private static void AdicionarPreFinalQueNaoCabe(
            List<string> avisos,
            ConfiguracaoDoApp configuracao,
            DateTime agora)
        {
            List<string> afetados = configuracao.Grade.Celulas
                .Where(celula => PreFinalNaoCabeNoDia(configuracao, celula, agora))
                .Select(celula => DescreverNoDia(configuracao.Grade, celula))
                .Distinct()
                .ToList();
            if (afetados.Count > 0)
            {
                avisos.Add("O pré-final não toca em "
                    + (afetados.Count > MaximoDeHorariosListados
                        ? afetados.Count + " horários"
                        : string.Join(", ", afetados))
                    + ": os minutos de antecedência são iguais ou maiores que a duração do horário.");
            }
        }

        private static bool PreFinalNaoCabeNoDia(ConfiguracaoDoApp configuracao, CelulaGrade celula, DateTime agora)
        {
            Horario horario = configuracao.Grade.ObterHorarioDoDia(celula.HorarioId, celula.Dia);
            return PreFinalNaoCabe(
                horario, CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, celula, agora));
        }

        /// <summary>So cita o dia quando ele tem horario proprio; o resto da linha aparece uma vez so.</summary>
        private static string DescreverNoDia(GradeSemanal grade, CelulaGrade celula)
        {
            string periodo = grade.ObterHorarioDoDia(celula.HorarioId, celula.Dia).ToString();
            return grade.ObterExcecao(celula.HorarioId, celula.Dia) == null
                ? periodo
                : periodo + " " + NomesDeDias.ObterComPreposicao(celula.Dia);
        }
    }
}
