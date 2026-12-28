using System;

namespace PadelAlarm.Core.Domain
{
    /// <summary>Um toque com data e hora marcadas, ja com a cascata resolvida.</summary>
    public sealed class Bip
    {
        public Bip(TipoBip tipo, Horario horario, DiaDaSemana dia, DateTime momento, string som)
        {
            Tipo = tipo;
            Horario = horario ?? throw new ArgumentNullException(nameof(horario));
            Dia = dia;
            Momento = momento;
            Som = som;
        }

        public TipoBip Tipo { get; }

        /// <summary>O efetivo do dia, que pode ter periodo diferente do molde.</summary>
        public Horario Horario { get; }

        /// <summary>Dia em que o horario comecou; se ele atravessa a meia-noite, o Momento ja e do dia seguinte.</summary>
        public DiaDaSemana Dia { get; }

        public DateTime Momento { get; }

        /// <summary>Nome do arquivo dentro da pasta de sons, sem caminho.</summary>
        public string Som { get; }
    }
}
