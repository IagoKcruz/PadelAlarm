using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    internal sealed class LinhaDaMatriz
    {
        public LinhaDaMatriz(
            Horario horario,
            string resumo,
            bool precisaDeAtencao,
            IReadOnlyDictionary<DiaDaSemana, EstadoDaCelula> estados)
        {
            Horario = horario;
            Resumo = resumo;
            PrecisaDeAtencao = precisaDeAtencao;
            Estados = estados;
        }

        public Horario Horario { get; }

        /// <summary>Situacao do pre-final do horario, abaixo do periodo.</summary>
        public string Resumo { get; }

        public bool PrecisaDeAtencao { get; }

        /// <summary>Valor null quando o horario nao foi configurado para o dia.</summary>
        public IReadOnlyDictionary<DiaDaSemana, EstadoDaCelula> Estados { get; }

        public bool NaoToca
        {
            get { return Estados.Values.All(estado => estado == null); }
        }
    }
}
