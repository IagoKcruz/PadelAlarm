using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>A pergunta de antes de "configurar para os dias da semana".</summary>
    internal static class DescricaoDaReplicacao
    {
        public static string Perguntar(AlcanceDaReplicacao alcance)
        {
            List<string> frases = new List<string>
            {
                Modelo.Preencher(
                    Textos.PerguntaReplicar,
                    alcance.Horarios == 1 ? Textos.UmHorario : Modelo.Preencher(Textos.HorariosContados, alcance.Horarios),
                    alcance.Dias == 1 ? Textos.UmDiaDaSemana : Modelo.Preencher(Textos.DiasDaSemanaContados, alcance.Dias))
            };
            if (alcance.ApagaAjustes)
            {
                frases.Add(Textos.ReplicarApagaAjustes);
            }

            if (alcance.Celulas.Travadas > 0)
            {
                frases.Add(DescricaoDaAlteracaoDeBip.DescreverTravadas(alcance.Celulas));
            }

            return string.Join(Environment.NewLine + Environment.NewLine, frases);
        }
    }
}
