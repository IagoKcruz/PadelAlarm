using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Os 3 botoes no cabecalho de cada dia: dia inteiro, manha e tarde.</summary>
    internal static class BotaoDoCabecalho
    {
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

        public static string ObterNome(ElementoDaMatriz elemento)
        {
            switch (elemento)
            {
                case ElementoDaMatriz.Manha:
                    return "manhã";
                case ElementoDaMatriz.Tarde:
                    return "tarde";
                default:
                    return "dia";
            }
        }

        /// <param name="editavel">Travado, o texto conta a situacao em vez de oferecer a acao.</param>
        public static string ObterTexto(ElementoDaMatriz elemento, bool desativado, bool editavel)
        {
            string nome = ObterNome(elemento);
            if (!desativado)
            {
                return "Desativar " + nome;
            }

            if (editavel)
            {
                return "Reativar " + nome;
            }

            switch (elemento)
            {
                case ElementoDaMatriz.Dia:
                    return "Dia desativado";
                case ElementoDaMatriz.Manha:
                    return "Manhã desativada";
                default:
                    return "Tarde desativada";
            }
        }
    }
}
