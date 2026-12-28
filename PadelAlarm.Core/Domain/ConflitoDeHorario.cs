namespace PadelAlarm.Core.Domain
{
    /// <summary>Dois horarios que se sobrepoem, no molde da semana ou em dias especificos.</summary>
    public sealed class ConflitoDeHorario
    {
        public ConflitoDeHorario(
            Horario horario,
            Horario conflito,
            DiaDaSemana? dia = null,
            DiaDaSemana? diaDoConflito = null)
        {
            Horario = horario;
            Conflito = conflito;
            Dia = dia;
            DiaDoConflito = diaDoConflito;
        }

        /// <summary>O horario que se tentou gravar, com o periodo que ele teria.</summary>
        public Horario Horario { get; }

        /// <summary>O horario ja existente, com o periodo efetivo no dia do conflito.</summary>
        public Horario Conflito { get; }

        /// <summary>Null quando o conflito esta no proprio molde e, portanto, em todos os dias.</summary>
        public DiaDaSemana? Dia { get; }

        /// <summary>So difere do Dia quando um dos dois atravessa a meia-noite.</summary>
        public DiaDaSemana? DiaDoConflito { get; }

        public override string ToString()
        {
            return "O horário " + Horario + DescreverDia(Dia)
                + " se sobrepõe ao horário " + Conflito + DescreverDia(DiaDoConflito) + ".";
        }

        private static string DescreverDia(DiaDaSemana? dia)
        {
            return dia.HasValue ? " de " + dia.Value.ToString().ToLowerInvariant() : string.Empty;
        }
    }
}
