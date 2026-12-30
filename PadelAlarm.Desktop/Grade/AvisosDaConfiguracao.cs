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
            IReadOnlyList<string> avisosDaPasta = null)
        {
            List<string> avisos = new List<string>(avisosDaPasta ?? Array.Empty<string>());

            if (avisoDeLeitura != null && configuracao.Grade.Horarios.Count == 0)
            {
                avisos.Add(avisoDeLeitura);
            }

            AdicionarHorariosSemDias(avisos, configuracao.Grade);
            AdicionarSomAusente(avisos, TipoBip.PreFinal, configuracao.PadraoGlobal.SomPreFinal, sons, pastaSons);
            AdicionarSomAusente(avisos, TipoBip.Final, configuracao.PadraoGlobal.SomFinal, sons, pastaSons);
            AdicionarPreFinalQueNaoCabe(avisos, configuracao, agora);
            return avisos;
        }

        private static void AdicionarHorariosSemDias(List<string> avisos, GradeSemanal grade)
        {
            int quantidade = grade.Horarios
                .Count(horario => Calendario.DiasDaSemana.Any(dia => grade.ObterCelula(horario.Id, dia) == null));
            if (quantidade > 0)
            {
                avisos.Add(quantidade == 1
                    ? Textos.AvisoUmHorarioNaoReplicado
                    : Modelo.Preencher(Textos.AvisoHorariosNaoReplicados, quantidade));
            }
        }

        private static void AdicionarSomAusente(
            List<string> avisos,
            TipoBip bip,
            string som,
            IReadOnlyList<string> sons,
            string pastaSons)
        {
            if (string.IsNullOrEmpty(som))
            {
                avisos.Add(bip == TipoBip.PreFinal ? Textos.AvisoPreFinalSemSom : Textos.AvisoFinalSemSom);
            }
            else if (!sons.Contains(som, StringComparer.OrdinalIgnoreCase))
            {
                avisos.Add(Modelo.Preencher(
                    bip == TipoBip.PreFinal ? Textos.AvisoSomDoPreFinalAusente : Textos.AvisoSomDoFinalAusente,
                    som,
                    pastaSons));
            }
        }

        private static void AdicionarPreFinalQueNaoCabe(
            List<string> avisos,
            ConfiguracaoDoApp configuracao,
            DateTime agora)
        {
            List<string> afetados = configuracao.Grade.Celulas
                .Where(celula => PreFinalNaoCabeNoDia(configuracao, celula, agora))
                .Select(celula => DescreverNoDia(configuracao, celula))
                .Distinct()
                .ToList();
            if (afetados.Count > 0)
            {
                avisos.Add(afetados.Count > MaximoDeHorariosListados
                    ? Modelo.Preencher(Textos.AvisoPreFinalNaoCabeEmVarios, afetados.Count)
                    : Modelo.Preencher(Textos.AvisoPreFinalNaoCabe, string.Join(", ", afetados)));
            }
        }

        private static bool PreFinalNaoCabeNoDia(ConfiguracaoDoApp configuracao, CelulaGrade celula, DateTime agora)
        {
            Horario horario = configuracao.Grade.ObterHorarioDoDia(celula.HorarioId, celula.Dia);
            return PreFinalNaoCabe(
                horario, CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, celula, agora));
        }

        /// <summary>So cita o dia quando ele tem horario proprio; o resto da linha aparece uma vez so.</summary>
        private static string DescreverNoDia(ConfiguracaoDoApp configuracao, CelulaGrade celula)
        {
            string periodo = configuracao.Grade.ObterHorarioDoDia(celula.HorarioId, celula.Dia).ToString();
            return DiferencaDoMolde.Obter(configuracao, celula.HorarioId, celula.Dia) == null
                ? periodo
                : periodo + " " + NomesDeDias.ObterComPreposicao(celula.Dia);
        }
    }
}
