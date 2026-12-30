using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Quais botoes de cada dia estao desativados. Calculado uma vez por mudanca, e nao a cada pintura: cada resposta
    /// percorre a coluna inteira.
    /// </summary>
    internal sealed class EstadosDoCabecalho
    {
        private readonly HashSet<ElementoDaMatriz>[] _desativados;

        public EstadosDoCabecalho(IReadOnlyList<LinhaDaMatriz> linhas)
        {
            _desativados = Calendario.DiasDaSemana
                .Select(dia => new HashSet<ElementoDaMatriz>(MatrizDaGrade.BotoesDoCabecalho.Where(elemento =>
                    MontadorDaMatriz.EstaDesativado(linhas, dia, BotaoDoCabecalho.ObterPeriodo(elemento)))))
                .ToArray();
        }

        /// <param name="elemento">Dia, Manha ou Tarde.</param>
        public bool EstaDesativado(DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            return _desativados[(int)dia - 1].Contains(elemento);
        }
    }
}
