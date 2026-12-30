using System.Collections.Generic;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    internal static class NomesDeDias
    {
        // Guardados aqui porque a grade pede o nome a cada pintura.
        private static readonly Dictionary<DiaDaSemana, string> Nomes = new Dictionary<DiaDaSemana, string>
        {
            { DiaDaSemana.Segunda, Textos.DiaSegunda },
            { DiaDaSemana.Terca, Textos.DiaTerca },
            { DiaDaSemana.Quarta, Textos.DiaQuarta },
            { DiaDaSemana.Quinta, Textos.DiaQuinta },
            { DiaDaSemana.Sexta, Textos.DiaSexta },
            { DiaDaSemana.Sabado, Textos.DiaSabado },
            { DiaDaSemana.Domingo, Textos.DiaDomingo }
        };

        private static readonly Dictionary<DiaDaSemana, string> ComPreposicao = new Dictionary<DiaDaSemana, string>
        {
            { DiaDaSemana.Segunda, Textos.DiaNaSegunda },
            { DiaDaSemana.Terca, Textos.DiaNaTerca },
            { DiaDaSemana.Quarta, Textos.DiaNaQuarta },
            { DiaDaSemana.Quinta, Textos.DiaNaQuinta },
            { DiaDaSemana.Sexta, Textos.DiaNaSexta },
            { DiaDaSemana.Sabado, Textos.DiaNoSabado },
            { DiaDaSemana.Domingo, Textos.DiaNoDomingo }
        };

        public static string Obter(DiaDaSemana dia)
        {
            return Nomes[dia];
        }

        /// <summary>Ex.: "na terça" e "no sábado".</summary>
        public static string ObterComPreposicao(DiaDaSemana dia)
        {
            return ComPreposicao[dia];
        }
    }
}
