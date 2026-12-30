using PadelAlarm.Core.Application;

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
                return Modelo.Preencher(ObterModeloDoCabecalho(alvo.Elemento), NomesDeDias.Obter(alvo.Dia.Value));
            }

            string horario = matriz.ObterLinha(alvo).Horario.ToString();
            return alvo.Dia == null
                ? Modelo.Preencher(Textos.LeitorHorario, horario)
                : Modelo.Preencher(ObterModeloDaCelula(alvo.Elemento), NomesDeDias.Obter(alvo.Dia.Value), horario);
        }

        /// <summary>Ex.: "Terca-3-Cadeado", em que 3 e o id do horario, ou "Terca-Manha" no cabecalho.</summary>
        public static string ObterIdentificador(AlvoDaMatriz alvo, MatrizDaGrade matriz)
        {
            return (alvo.Dia.HasValue ? alvo.Dia + "-" : string.Empty)
                + (alvo.EhDoCabecalho ? string.Empty : matriz.ObterLinha(alvo).Horario.Id + "-")
                + alvo.Elemento;
        }

        private static string ObterModeloDoCabecalho(ElementoDaMatriz elemento)
        {
            switch (elemento)
            {
                case ElementoDaMatriz.Manha:
                    return Textos.LeitorDesativarManha;
                case ElementoDaMatriz.Tarde:
                    return Textos.LeitorDesativarTarde;
                default:
                    return Textos.LeitorDesativarDia;
            }
        }

        private static string ObterModeloDaCelula(ElementoDaMatriz elemento)
        {
            switch (elemento)
            {
                case ElementoDaMatriz.TodosOsBips:
                    return Textos.LeitorCelulaTodosOsBips;
                case ElementoDaMatriz.BipFinal:
                    return Textos.LeitorCelulaBipFinal;
                case ElementoDaMatriz.BipPreFinal:
                    return Textos.LeitorCelulaBipPreFinal;
                case ElementoDaMatriz.Cadeado:
                    return Textos.LeitorCelulaCadeado;
                default:
                    return Textos.LeitorCelulaOpcoes;
            }
        }
    }
}
