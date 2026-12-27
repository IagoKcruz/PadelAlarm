using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    internal static class NomesDeDias
    {
        public static string Obter(DiaDaSemana dia)
        {
            switch (dia)
            {
                case DiaDaSemana.Terca:
                    return "Terça";
                case DiaDaSemana.Sabado:
                    return "Sábado";
                default:
                    return dia.ToString();
            }
        }
    }
}
