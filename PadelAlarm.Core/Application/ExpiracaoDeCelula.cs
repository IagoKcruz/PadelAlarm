using System;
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
            return horario.AtravessaMeiaNoite
                ? viradaDoDia + horario.Fim + FolgaAposFim
                : viradaDoDia;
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
    }
}
