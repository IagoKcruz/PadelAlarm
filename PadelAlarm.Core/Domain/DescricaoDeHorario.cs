using PadelAlarm.Core.Application;

namespace PadelAlarm.Core.Domain
{
    internal static class DescricaoDeHorario
    {
        /// <param name="dia">Null quando o horario e o do molde.</param>
        public static string Descrever(Horario horario, DiaDaSemana? dia)
        {
            return dia.HasValue
                ? Modelo.Preencher(Mensagens.HorarioDeUmDia, horario, dia.Value.ToString().ToLowerInvariant())
                : horario.ToString();
        }
    }
}
