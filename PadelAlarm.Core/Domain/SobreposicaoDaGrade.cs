using System.Collections.Generic;
using System.Linq;

namespace PadelAlarm.Core.Domain
{
    /// <summary>
    /// Validacao do molde e de cada dia. Os dias consideram a lista inteira, mesmo o que ainda nao foi replicado:
    /// assim "configurar para os dias da semana" nunca cria uma sobreposicao.
    /// </summary>
    public static class SobreposicaoDaGrade
    {
        /// <param name="candidatoId">Horario sendo gravado, para o conflito ser descrito a partir dele.</param>
        /// <param name="diaDoCandidato">Dia sendo gravado, quando a alteracao e de um dia so.</param>
        /// <returns>O primeiro conflito, ou null.</returns>
        public static ConflitoDeHorario Procurar(
            IReadOnlyList<Horario> horarios,
            IReadOnlyList<ExcecaoDeHorario> excecoes,
            int? candidatoId = null,
            DiaDaSemana? diaDoCandidato = null)
        {
            // Sem periodo proprio, todos os dias sao iguais ao molde e a comparacao dele ja basta.
            return ProcurarNoMolde(horarios, candidatoId)
                ?? (excecoes.Any(excecao => excecao.PossuiPeriodo)
                    ? ProcurarNosDias(horarios, excecoes, candidatoId, diaDoCandidato)
                    : null);
        }

        private static ConflitoDeHorario ProcurarNoMolde(IReadOnlyList<Horario> horarios, int? candidatoId)
        {
            for (int indice = 0; indice < horarios.Count; indice++)
            {
                for (int seguinte = indice + 1; seguinte < horarios.Count; seguinte++)
                {
                    Horario anterior = horarios[indice];
                    Horario posterior = horarios[seguinte];
                    if (anterior.Sobrepoe(posterior))
                    {
                        return anterior.Id == candidatoId
                            ? new ConflitoDeHorario(anterior, posterior)
                            : new ConflitoDeHorario(posterior, anterior);
                    }
                }
            }

            return null;
        }

        private static ConflitoDeHorario ProcurarNosDias(
            IReadOnlyList<Horario> horarios,
            IReadOnlyList<ExcecaoDeHorario> excecoes,
            int? candidatoId,
            DiaDaSemana? diaDoCandidato)
        {
            List<OcorrenciaDeHorario> ocorrencias = Calendario.DiasDaSemana
                .SelectMany(dia => horarios.Select(horario => CriarOcorrencia(horario, dia, excecoes)))
                .ToList();

            for (int indice = 0; indice < ocorrencias.Count; indice++)
            {
                for (int seguinte = indice + 1; seguinte < ocorrencias.Count; seguinte++)
                {
                    OcorrenciaDeHorario anterior = ocorrencias[indice];
                    OcorrenciaDeHorario posterior = ocorrencias[seguinte];
                    if (anterior.Sobrepoe(posterior))
                    {
                        bool anteriorEOCandidato = anterior.Horario.Id == candidatoId
                            && (!diaDoCandidato.HasValue || anterior.Dia == diaDoCandidato);
                        return anteriorEOCandidato
                            ? CriarConflito(anterior, posterior)
                            : CriarConflito(posterior, anterior);
                    }
                }
            }

            return null;
        }

        private static OcorrenciaDeHorario CriarOcorrencia(
            Horario horario,
            DiaDaSemana dia,
            IReadOnlyList<ExcecaoDeHorario> excecoes)
        {
            ExcecaoDeHorario excecao = excecoes
                .FirstOrDefault(candidata => candidata.HorarioId == horario.Id && candidata.Dia == dia);
            return new OcorrenciaDeHorario(excecao == null ? horario : excecao.AplicarAo(horario), dia);
        }

        private static ConflitoDeHorario CriarConflito(OcorrenciaDeHorario candidato, OcorrenciaDeHorario existente)
        {
            return new ConflitoDeHorario(candidato.Horario, existente.Horario, candidato.Dia, existente.Dia);
        }
    }
}
