using System.Collections.Generic;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Os 3 botoes no cabecalho de cada dia: dia inteiro, manha e tarde.</summary>
    internal static class BotaoDoCabecalho
    {
        /// <summary>De cima para baixo.</summary>
        internal static readonly IReadOnlyList<ElementoDaMatriz> Todos = new[]
        {
            ElementoDaMatriz.Dia,
            ElementoDaMatriz.Manha,
            ElementoDaMatriz.Tarde
        };

        // Guardados aqui porque a grade pede estes textos a cada pintura.
        private static readonly Dictionary<ElementoDaMatriz, string> Desativar = new Dictionary<ElementoDaMatriz, string>
        {
            { ElementoDaMatriz.Dia, Textos.BotaoDesativarDia },
            { ElementoDaMatriz.Manha, Textos.BotaoDesativarManha },
            { ElementoDaMatriz.Tarde, Textos.BotaoDesativarTarde }
        };

        private static readonly Dictionary<ElementoDaMatriz, string> Reativar = new Dictionary<ElementoDaMatriz, string>
        {
            { ElementoDaMatriz.Dia, Textos.BotaoReativarDia },
            { ElementoDaMatriz.Manha, Textos.BotaoReativarManha },
            { ElementoDaMatriz.Tarde, Textos.BotaoReativarTarde }
        };

        private static readonly Dictionary<ElementoDaMatriz, string> Desativado = new Dictionary<ElementoDaMatriz, string>
        {
            { ElementoDaMatriz.Dia, Textos.SituacaoDiaDesativado },
            { ElementoDaMatriz.Manha, Textos.SituacaoManhaDesativada },
            { ElementoDaMatriz.Tarde, Textos.SituacaoTardeDesativada }
        };

        /// <summary>Null para o dia inteiro.</summary>
        public static PeriodoDoDia? ObterPeriodo(ElementoDaMatriz elemento)
        {
            switch (elemento)
            {
                case ElementoDaMatriz.Manha:
                    return PeriodoDoDia.Manha;
                case ElementoDaMatriz.Tarde:
                    return PeriodoDoDia.Tarde;
                default:
                    return null;
            }
        }

        /// <param name="editavel">Travado, o texto conta a situacao em vez de oferecer a acao.</param>
        public static string ObterTexto(ElementoDaMatriz elemento, bool desativado, bool editavel)
        {
            if (!desativado)
            {
                return Desativar[elemento];
            }

            return editavel ? Reativar[elemento] : Desativado[elemento];
        }
    }
}
