using System;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Core.Domain
{
    /// <summary>A antecedencia do pre-final e igual ou maior que a duracao do horario.</summary>
    public sealed class MinutosNaoCabemException : ArgumentException
    {
        /// <param name="dia">Null quando o problema esta no molde.</param>
        public MinutosNaoCabemException(Horario horario, DiaDaSemana? dia)
            : base(Modelo.Preencher(Mensagens.MinutosNaoCabemNoHorario, DescricaoDeHorario.Descrever(horario, dia)))
        {
            Horario = horario;
            Dia = dia;
        }

        public Horario Horario { get; }

        public DiaDaSemana? Dia { get; }
    }
}
