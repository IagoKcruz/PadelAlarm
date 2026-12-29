using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>O que uma celula tem de diferente, em texto.</summary>
    internal static class TextoDaCelula
    {
        /// <summary>Textos para a faixa da celula, do mais completo ao mais curto, ou vazio se ela segue o molde.</summary>
        public static IReadOnlyList<string> ObterFaixa(EstadoDaCelula estado)
        {
            if (!estado.DifereDoMolde)
            {
                return Array.Empty<string>();
            }

            string minutos = estado.Configuracao.MinutosPreFinal + " min";
            if (!estado.Excecao.PossuiPeriodo)
            {
                return new[] { "pré-final " + minutos, "pré " + minutos };
            }

            string periodo = estado.Horario.ToString();
            return estado.Excecao.MinutosPreFinal.HasValue
                ? new[] { periodo + " · pré " + minutos, periodo }
                : new[] { periodo };
        }

        /// <summary>Situacao por extenso, para a dica do mouse e para o leitor de tela.</summary>
        public static string Descrever(EstadoDaCelula estado)
        {
            List<string> partes = new List<string>
            {
                estado.DifereDoMolde && estado.Excecao.PossuiPeriodo
                    ? "Horário próprio deste dia: " + estado.Horario + "."
                    : "Horário: " + estado.Horario + "."
            };
            partes.Add("Pré-final " + estado.Configuracao.MinutosPreFinal + " min antes"
                + (estado.DifereDoMolde && estado.Excecao.MinutosPreFinal.HasValue ? ", só neste dia." : "."));
            partes.Add(estado.CadeadoFechado ? "Cadeado fechado." : "Cadeado aberto.");
            if (estado.PossuiAlteracao && !estado.CadeadoFechado)
            {
                partes.Add("Bips mudados só até este dia acabar.");
            }

            if (AvisosDaConfiguracao.PreFinalNaoCabe(estado.Horario, estado.Configuracao))
            {
                partes.Add("O pré-final NÃO toca: os minutos não cabem na duração do horário.");
            }

            return string.Join(" ", partes);
        }
    }
}
