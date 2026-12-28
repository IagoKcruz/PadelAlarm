namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Nomes para UI Automation, ex.: "Terça 06:00-07:15, cadeado". Usam o horario do molde, para o nome nao mudar
    /// quando o dia ganha horario proprio; o que vale no dia esta na descricao.
    /// </summary>
    internal static class NomesDaMatriz
    {
        public static string Obter(AlvoDaMatriz alvo, MatrizDaGrade matriz)
        {
            if (alvo.EhDoCabecalho)
            {
                return NomesDeDias.Obter(alvo.Dia.Value) + ", desativar " + BotaoDoCabecalho.ObterNome(alvo.Elemento);
            }

            string horario = matriz.ObterLinha(alvo).Horario.ToString();
            return alvo.Dia == null
                ? "Horário " + horario
                : NomesDeDias.Obter(alvo.Dia.Value) + " " + horario + ", " + ObterParte(alvo.Elemento);
        }

        /// <summary>Ex.: "Terca-3-Cadeado", em que 3 e o id do horario, ou "Terca-Manha" no cabecalho.</summary>
        public static string ObterIdentificador(AlvoDaMatriz alvo, MatrizDaGrade matriz)
        {
            return (alvo.Dia.HasValue ? alvo.Dia + "-" : string.Empty)
                + (alvo.EhDoCabecalho ? string.Empty : matriz.ObterLinha(alvo).Horario.Id + "-")
                + alvo.Elemento;
        }

        private static string ObterParte(ElementoDaMatriz elemento)
        {
            switch (elemento)
            {
                case ElementoDaMatriz.TodosOsBips:
                    return "todos os bips";
                case ElementoDaMatriz.BipFinal:
                    return "bip final";
                case ElementoDaMatriz.BipPreFinal:
                    return "bip pré-final";
                case ElementoDaMatriz.Cadeado:
                    return "cadeado";
                default:
                    return "opções";
            }
        }
    }
}
