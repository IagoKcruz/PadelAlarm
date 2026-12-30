using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public static class DiferencaDoMolde
    {
        /// <summary>
        /// O periodo e os minutos que o dia mostra de diferente do molde, ou null. Na celula travada inclui o que o
        /// cadeado guardou e o molde deixou de ter.
        /// </summary>
        public static ExcecaoDeHorario Obter(ConfiguracaoDoApp configuracao, int horarioId, DiaDaSemana dia)
        {
            ExcecaoDeHorario excecao = configuracao.Grade.ObterExcecao(horarioId, dia);
            HorarioGuardado guardado = configuracao.Grade.ObterCelula(horarioId, dia)?.Guardado;
            if (guardado == null)
            {
                return excecao;
            }

            Horario molde = configuracao.Grade.ObterHorario(horarioId);
            int minutosDoMolde = molde.MinutosPreFinal ?? configuracao.PadraoGlobal.MinutosPreFinal;
            bool mostraPeriodo = (excecao != null && excecao.PossuiPeriodo) || !guardado.TemOPeriodoDe(molde);
            bool mostraMinutos = excecao?.MinutosPreFinal != null || guardado.MinutosPreFinal != minutosDoMolde;
            if (!mostraPeriodo)
            {
                return mostraMinutos
                    ? new ExcecaoDeHorario(horarioId, dia, null, null, guardado.MinutosPreFinal)
                    : null;
            }

            return new ExcecaoDeHorario(
                horarioId, dia, guardado.Inicio, guardado.Fim, mostraMinutos ? guardado.MinutosPreFinal : (int?)null);
        }
    }
}
