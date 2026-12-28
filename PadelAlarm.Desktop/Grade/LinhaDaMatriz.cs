using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    internal sealed class LinhaDaMatriz
    {
        public LinhaDaMatriz(Horario horario, IReadOnlyDictionary<DiaDaSemana, EstadoDaCelula> estados)
        {
            Horario = horario;
            Estados = estados;
        }

        /// <summary>O horario no molde, que da nome a linha. O que vale em cada dia esta no estado da celula.</summary>
        public Horario Horario { get; }

        /// <summary>Valor null quando o horario nao foi configurado para o dia.</summary>
        public IReadOnlyDictionary<DiaDaSemana, EstadoDaCelula> Estados { get; }

        public bool NaoToca
        {
            get { return Estados.Values.All(estado => estado == null); }
        }

        /// <summary>A linha fica mais alta para caber a faixa com o horario proprio.</summary>
        public bool PossuiHorarioProprio
        {
            get { return Estados.Values.Any(estado => estado != null && estado.DifereDoMolde); }
        }
    }
}
