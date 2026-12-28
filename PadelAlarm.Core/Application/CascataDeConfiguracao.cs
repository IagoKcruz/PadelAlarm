using System;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public static class CascataDeConfiguracao
    {
        /// <param name="horario">O efetivo do dia (GradeSemanal.ObterHorarioDoDia), que ja traz os minutos proprios.</param>
        /// <param name="momento">Instante para o qual a resposta vale; alteracao temporaria vencida nele e ignorada.</param>
        public static ConfiguracaoBip Resolver(
            ConfiguracaoBip padraoGlobal,
            Horario horario,
            CelulaGrade celula,
            DateTime momento)
        {
            bool usaCelula = celula != null && !ExpiracaoDeCelula.EstaVencida(celula, momento);
            bool? preFinalDaCelula = usaCelula ? celula.PreFinalLigado : null;
            bool? finalDaCelula = usaCelula ? celula.FinalLigado : null;

            return new ConfiguracaoBip(
                preFinalDaCelula ?? horario.PreFinalLigado ?? padraoGlobal.PreFinalLigado,
                finalDaCelula ?? horario.FinalLigado ?? padraoGlobal.FinalLigado,
                horario.MinutosPreFinal ?? padraoGlobal.MinutosPreFinal,
                padraoGlobal.SomPreFinal,
                padraoGlobal.SomFinal);
        }
    }
}
