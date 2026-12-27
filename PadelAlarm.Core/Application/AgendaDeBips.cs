using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public static class AgendaDeBips
    {
        public static IReadOnlyList<Bip> Calcular(ConfiguracaoDoApp configuracao, DateTime depoisDe, DateTime ate)
        {
            List<Bip> bips = new List<Bip>();

            // Comeca na vespera por causa dos horarios que atravessam a meia-noite.
            for (DateTime data = depoisDe.Date.AddDays(-1); data <= ate.Date; data = data.AddDays(1))
            {
                DiaDaSemana dia = Calendario.ObterDia(data);
                foreach (Horario horario in configuracao.Grade.Horarios)
                {
                    CelulaGrade celula = configuracao.Grade.ObterCelula(horario.Id, dia);
                    if (celula != null)
                    {
                        AdicionarBips(bips, configuracao.PadraoGlobal, horario, celula, data);
                    }
                }
            }

            return bips
                .Where(bip => bip.Momento > depoisDe && bip.Momento <= ate)
                .OrderBy(bip => bip.Momento)
                .ToList()
                .AsReadOnly();
        }

        private static void AdicionarBips(
            List<Bip> bips,
            ConfiguracaoBip padraoGlobal,
            Horario horario,
            CelulaGrade celula,
            DateTime data)
        {
            DateTime inicio = data + horario.Inicio;
            DateTime fim = inicio + horario.Duracao;

            ConfiguracaoBip noFim = CascataDeConfiguracao.Resolver(padraoGlobal, horario, celula, fim);
            if (noFim.FinalLigado)
            {
                bips.Add(new Bip(TipoBip.Final, horario, celula.Dia, fim, noFim.SomFinal));
            }

            DateTime preFinal = fim.AddMinutes(-noFim.MinutosPreFinal);
            ConfiguracaoBip noPreFinal = CascataDeConfiguracao.Resolver(padraoGlobal, horario, celula, preFinal);

            // Minutagem global maior que um horario curto cairia dentro do horario anterior.
            if (noPreFinal.PreFinalLigado && preFinal > inicio)
            {
                bips.Add(new Bip(TipoBip.PreFinal, horario, celula.Dia, preFinal, noPreFinal.SomPreFinal));
            }
        }
    }
}
