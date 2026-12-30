using System;
using System.Collections.Generic;
using System.Linq;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O que uma lista suspensa oferece e qual opcao esta valendo.</summary>
    internal sealed class EscolhaDeLista
    {
        private EscolhaDeLista(IReadOnlyList<OpcaoDeLista> opcoes, int selecionada)
        {
            Opcoes = opcoes;
            Selecionada = selecionada;
        }

        public IReadOnlyList<OpcaoDeLista> Opcoes { get; }

        public int Selecionada { get; }

        /// <summary>O valor gravado que sumiu entra no fim, com textoSeAusente, para a tela nao fingir outra escolha.</summary>
        public static EscolhaDeLista Criar(IEnumerable<OpcaoDeLista> disponiveis, string valor, string textoSeAusente)
        {
            List<OpcaoDeLista> opcoes = disponiveis.ToList();
            if (!opcoes.Any(opcao => EhMesmoValor(opcao.Valor, valor)))
            {
                opcoes.Add(new OpcaoDeLista(valor, textoSeAusente));
            }

            return new EscolhaDeLista(opcoes, opcoes.FindIndex(opcao => EhMesmoValor(opcao.Valor, valor)));
        }

        public static bool EhMesmoValor(string primeiro, string segundo)
        {
            return string.Equals(primeiro ?? string.Empty, segundo ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
    }
}
