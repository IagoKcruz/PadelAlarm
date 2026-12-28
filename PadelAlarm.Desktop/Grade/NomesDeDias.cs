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

        /// <summary>Ex.: "na terça" e "no sábado".</summary>
        public static string ObterComPreposicao(DiaDaSemana dia)
        {
            bool masculino = dia == DiaDaSemana.Sabado || dia == DiaDaSemana.Domingo;
            return (masculino ? "no " : "na ") + Obter(dia).ToLowerInvariant();
        }
    }
}
