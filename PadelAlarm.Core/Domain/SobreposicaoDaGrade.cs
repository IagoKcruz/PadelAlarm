using System;
using System.Collections.Generic;
using System.Linq;

namespace PadelAlarm.Core.Domain
{
    /// <summary>
    /// Validacao do molde e de cada dia. Os dias consideram a lista inteira, mesmo o que ainda nao foi replicado:
    /// assim "configurar para os dias da semana" nunca cria uma sobreposicao. Celula travada conta com o periodo que o
    /// cadeado guardou.
    /// </summary>
    public static class SobreposicaoDaGrade
    {
        /// <param name="candidatoId">Horario sendo gravado, para o conflito ser descrito a partir dele.</param>
        /// <param name="diaDoCandidato">Dia sendo gravado, quando a alteracao e de um dia so.</param>
        /// <returns>O primeiro conflito, ou null.</returns>
        public static ConflitoDeHorario Procurar(
            IReadOnlyList<Horario> horarios,
            IReadOnlyList<CelulaGrade> celulas,
            IReadOnlyList<ExcecaoDeHorario> excecoes,
            int? candidatoId = null,
            DiaDaSemana? diaDoCandidato = null)
        {
            // Sem periodo proprio, todos os dias sao iguais ao molde e a comparacao dele ja basta.
            return ProcurarNoMolde(horarios, candidatoId)
                ?? (excecoes.Any(excecao => excecao.PossuiPeriodo) || AlgumaTravadaDifereDoMolde(horarios, celulas)
                    ? ProcurarNosDias(horarios, celulas, excecoes, candidatoId, diaDoCandidato)
                    : null);
        }

        private static bool AlgumaTravadaDifereDoMolde(
            IReadOnlyList<Horario> horarios,
            IReadOnlyList<CelulaGrade> celulas)
        {
            return celulas.Any(celula => celula.Guardado != null
                && !celula.Guardado.TemOPeriodoDe(horarios.First(horario => horario.Id == celula.HorarioId)));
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
            IReadOnlyList<CelulaGrade> celulas,
            IReadOnlyList<ExcecaoDeHorario> excecoes,
            int? candidatoId,
            DiaDaSemana? diaDoCandidato)
        {
            Dictionary<Tuple<int, DiaDaSemana>, HorarioGuardado> guardados = celulas
                .Where(celula => celula.Guardado != null)
                .ToDictionary(celula => Tuple.Create(celula.HorarioId, celula.Dia), celula => celula.Guardado);
            Dictionary<Tuple<int, DiaDaSemana>, ExcecaoDeHorario> proprios = excecoes
                .ToDictionary(excecao => Tuple.Create(excecao.HorarioId, excecao.Dia));
            List<OcorrenciaDeHorario> ocorrencias = Calendario.DiasDaSemana
                .SelectMany(dia => horarios.Select(horario => CriarOcorrencia(horario, dia, guardados, proprios)))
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
            Dictionary<Tuple<int, DiaDaSemana>, HorarioGuardado> guardados,
            Dictionary<Tuple<int, DiaDaSemana>, ExcecaoDeHorario> excecoes)
        {
            Tuple<int, DiaDaSemana> chave = Tuple.Create(horario.Id, dia);
            HorarioGuardado guardado;
            ExcecaoDeHorario excecao;
            guardados.TryGetValue(chave, out guardado);
            excecoes.TryGetValue(chave, out excecao);
            return new OcorrenciaDeHorario(
                guardado?.AplicarAo(horario) ?? excecao?.AplicarAo(horario) ?? horario, dia);
        }

        private static ConflitoDeHorario CriarConflito(OcorrenciaDeHorario candidato, OcorrenciaDeHorario existente)
        {
            return new ConflitoDeHorario(candidato.Horario, existente.Horario, candidato.Dia, existente.Dia);
        }
    }
}
