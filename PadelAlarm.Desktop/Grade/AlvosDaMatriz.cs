using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Quais partes a matriz tem e qual delas esta em um ponto.</summary>
    internal static class AlvosDaMatriz
    {
        /// <summary>
        /// Tudo o que existe na matriz, na ordem de leitura. Devolve a propria lista anterior quando nada mudou: trocar a
        /// lista a cada gravacao faria o leitor de tela perder o elemento em que ele esta.
        /// </summary>
        public static IReadOnlyList<AlvoDaMatriz> Atualizar(
            IReadOnlyList<AlvoDaMatriz> anteriores,
            IReadOnlyList<LinhaDaMatriz> linhas)
        {
            List<AlvoDaMatriz> alvos = Calendario.DiasDaSemana
                .SelectMany(dia => BotaoDoCabecalho.Todos.Select(elemento => new AlvoDaMatriz(elemento, -1, dia)))
                .ToList();
            for (int linha = 0; linha < linhas.Count; linha++)
            {
                alvos.Add(new AlvoDaMatriz(ElementoDaMatriz.Horario, linha, null));
                foreach (DiaDaSemana dia in Calendario.DiasDaSemana.Where(dia => linhas[linha].Estados[dia] != null))
                {
                    alvos.AddRange(MarcacaoDaCelula.CheckBoxes.Select(elemento => new AlvoDaMatriz(elemento, linha, dia)));
                    alvos.Add(new AlvoDaMatriz(ElementoDaMatriz.Cadeado, linha, dia));
                    alvos.Add(new AlvoDaMatriz(ElementoDaMatriz.Menu, linha, dia));
                }
            }

            bool iguais = alvos.Count == anteriores.Count
                && alvos.Zip(anteriores, (novo, anterior) => novo.EhIgual(anterior)).All(igual => igual);
            return iguais ? anteriores : alvos;
        }

        /// <summary>O que recebe clique e realce do mouse naquele ponto, ou null. O rotulo do horario nao recebe.</summary>
        public static AlvoDaMatriz Localizar(
            IReadOnlyList<AlvoDaMatriz> alvos,
            GeometriaDaMatriz geometria,
            Point ponto)
        {
            bool noCabecalho = ponto.Y < geometria.AlturaDoCabecalho;
            return alvos.FirstOrDefault(alvo => alvo.Elemento != ElementoDaMatriz.Horario
                && alvo.EhDoCabecalho == noCabecalho
                && geometria.Obter(alvo).Contains(ponto));
        }
    }
}
