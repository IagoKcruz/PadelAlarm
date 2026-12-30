using System;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Regra do cadeado aberto: a alteracao vale ate acabar o dia da propria celula. Assim desativar na segunda
    /// a coluna de quarta continua valendo na quarta.
    /// </summary>
    public static class ExpiracaoDeCelula
    {
        private const int DiasPorSemana = 7;

        // O bip final das 00:00 e verificado logo depois da virada; sem folga, a limpeza religaria o bip antes dele.
        private static readonly TimeSpan FolgaAposFim = TimeSpan.FromMinutes(5);

        private static readonly TimeSpan ValidadeMaxima = TimeSpan.FromDays(DiasPorSemana + 2);

        public static DateTime Calcular(Horario horario, DiaDaSemana dia, DateTime agora)
        {
            DateTime ontem = agora.Date.AddDays(-1);
            bool ocorrenciaDeOntemEmAndamento = horario.AtravessaMeiaNoite
                && Calendario.ObterDia(ontem) == dia
                && agora.TimeOfDay < horario.Fim;

            if (ocorrenciaDeOntemEmAndamento)
            {
                return agora.Date + horario.Fim + FolgaAposFim;
            }

            int diasAteOcorrencia = ((int)dia - (int)Calendario.ObterDia(agora) + DiasPorSemana) % DiasPorSemana;
            DateTime viradaDoDia = agora.Date.AddDays(diasAteOcorrencia + 1);
            return viradaDoDia + ObterSobraDepoisDaVirada(horario);
        }

        /// <summary>
        /// Mantem a alteracao temporaria presa a mesma ocorrencia quando o periodo do horario muda. Recalcular a partir
        /// de agora poderia empurrar para a semana seguinte uma alteracao que era so de ontem.
        /// </summary>
        public static CelulaGrade AcompanharPeriodo(CelulaGrade celula, Horario anterior, Horario novo, DateTime agora)
        {
            TimeSpan diferenca = ObterSobraDepoisDaVirada(novo) - ObterSobraDepoisDaVirada(anterior);
            if (diferenca == TimeSpan.Zero || !celula.ExpiraEm.HasValue || EstaVencida(celula, agora))
            {
                return celula;
            }

            return new CelulaGrade(
                celula.HorarioId,
                celula.Dia,
                celula.PreFinalLigado,
                celula.FinalLigado,
                false,
                celula.ExpiraEm + diferenca);
        }

        /// <summary>AcompanharPeriodo em todas as celulas, depois de uma alteracao no periodo de algum horario.</summary>
        internal static GradeSemanal AcompanharPeriodos(GradeSemanal anterior, GradeSemanal nova, DateTime agora)
        {
            return nova.ComCelulas(nova.Celulas.Select(celula => AcompanharPeriodo(
                celula,
                anterior.ObterHorarioDoDia(celula.HorarioId, celula.Dia),
                nova.ObterHorarioDoDia(celula.HorarioId, celula.Dia),
                agora)));
        }

        internal static CelulaGrade LimparSeVencida(CelulaGrade celula, DateTime agora)
        {
            return EstaVencida(celula, agora) ? new CelulaGrade(celula.HorarioId, celula.Dia) : celula;
        }

        public static bool EstaVencida(CelulaGrade celula, DateTime momento)
        {
            if (celula.CadeadoFechado || !celula.PossuiAlteracao)
            {
                return false;
            }

            // Validade alem do maximo so existe se o relogio do PC estava adiantado; sem isto o bip ficaria mudo por anos.
            return !celula.ExpiraEm.HasValue
                || momento >= celula.ExpiraEm.Value
                || celula.ExpiraEm.Value - momento > ValidadeMaxima;
        }

        private static TimeSpan ObterSobraDepoisDaVirada(Horario horario)
        {
            return horario.AtravessaMeiaNoite ? horario.Fim + FolgaAposFim : TimeSpan.Zero;
        }
    }
}
