using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Que horario esta em andamento, com os bips ligados ou nao.</summary>
    public static class HorarioDoMomento
    {
        private const int DiasDaSemana = 7;

        /// <summary>Null no intervalo entre horarios. No instante da virada, vale o que comeca.</summary>
        public static HorarioNaData ObterAtual(GradeSemanal grade, DateTime agora)
        {
            // Comeca na vespera por causa dos horarios que atravessam a meia-noite.
            return Listar(grade, agora.Date.AddDays(-1), 2)
                .FirstOrDefault(ocorrencia => ocorrencia.Inicio <= agora && agora < ocorrencia.Fim);
        }

        /// <summary>O proximo a comecar, ou null se nenhum horario foi configurado para os dias.</summary>
        public static HorarioNaData ObterProximo(GradeSemanal grade, DateTime agora)
        {
            return Listar(grade, agora.Date, DiasDaSemana + 1)
                .Where(ocorrencia => ocorrencia.Inicio > agora)
                .OrderBy(ocorrencia => ocorrencia.Inicio)
                .FirstOrDefault();
        }

        private static IEnumerable<HorarioNaData> Listar(GradeSemanal grade, DateTime primeira, int dias)
        {
            return Enumerable.Range(0, dias)
                .Select(posicao => primeira.AddDays(posicao))
                .SelectMany(data => grade.Celulas
                    .Where(celula => celula.Dia == Calendario.ObterDia(data))
                    .Select(celula => Criar(grade, celula, data)));
        }

        private static HorarioNaData Criar(GradeSemanal grade, CelulaGrade celula, DateTime data)
        {
            Horario horario = grade.ObterHorarioDoDia(celula.HorarioId, celula.Dia);
            DateTime inicio = data + horario.Inicio;
            return new HorarioNaData(celula.HorarioId, celula.Dia, inicio, inicio + horario.Duracao);
        }
    }
}
