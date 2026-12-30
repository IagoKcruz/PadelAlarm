using PadelAlarm.Core.Application;

namespace PadelAlarm.Core.Domain
{
    internal static class DescricaoDeHorario
    {
        /// <param name="dia">Null quando o horario e o do molde.</param>
        public static string Descrever(Horario horario, DiaDaSemana? dia)
        {
            return dia.HasValue
                ? Modelo.Preencher(Mensagens.HorarioDeUmDia, horario, ObterNome(dia.Value))
                : horario.ToString();
        }

        private static string ObterNome(DiaDaSemana dia)
        {
            switch (dia)
            {
                case DiaDaSemana.Segunda:
                    return Mensagens.NomeDoDiaSegunda;
                case DiaDaSemana.Terca:
                    return Mensagens.NomeDoDiaTerca;
                case DiaDaSemana.Quarta:
                    return Mensagens.NomeDoDiaQuarta;
                case DiaDaSemana.Quinta:
                    return Mensagens.NomeDoDiaQuinta;
                case DiaDaSemana.Sexta:
                    return Mensagens.NomeDoDiaSexta;
                case DiaDaSemana.Sabado:
                    return Mensagens.NomeDoDiaSabado;
                default:
                    return Mensagens.NomeDoDiaDomingo;
            }
        }
    }
}
