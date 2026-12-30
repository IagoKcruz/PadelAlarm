using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>O que uma celula tem de diferente, em texto.</summary>
    internal static class TextoDaCelula
    {
        // Guardados aqui porque ObterFaixa e chamada na pintura da grade.
        private static readonly string FaixaDosMinutos = Textos.FaixaMinutos;
        private static readonly string FaixaDosMinutosCurta = Textos.FaixaMinutosCurta;
        private static readonly string FaixaDoPeriodoComMinutos = Textos.FaixaPeriodoComMinutos;

        /// <summary>Textos para a faixa da celula, do mais completo ao mais curto, ou vazio se ela segue o molde.</summary>
        public static IReadOnlyList<string> ObterFaixa(EstadoDaCelula estado)
        {
            if (!estado.DifereDoMolde)
            {
                return Array.Empty<string>();
            }

            int minutos = estado.Configuracao.MinutosPreFinal;
            if (!estado.Excecao.PossuiPeriodo)
            {
                return new[]
                {
                    Modelo.Preencher(FaixaDosMinutos, minutos),
                    Modelo.Preencher(FaixaDosMinutosCurta, minutos)
                };
            }

            string periodo = estado.Horario.ToString();
            return estado.Excecao.MinutosPreFinal.HasValue
                ? new[] { Modelo.Preencher(FaixaDoPeriodoComMinutos, periodo, minutos), periodo }
                : new[] { periodo };
        }

        /// <summary>Situacao por extenso, para a dica do mouse e para o leitor de tela.</summary>
        public static string Descrever(EstadoDaCelula estado)
        {
            List<string> partes = new List<string>
            {
                Modelo.Preencher(
                    estado.DifereDoMolde && estado.Excecao.PossuiPeriodo
                        ? Textos.CelulaHorarioProprio
                        : Textos.CelulaHorario,
                    estado.Horario)
            };
            partes.Add(Modelo.Preencher(
                estado.DifereDoMolde && estado.Excecao.MinutosPreFinal.HasValue
                    ? Textos.CelulaMinutosSoNesteDia
                    : Textos.CelulaMinutos,
                estado.Configuracao.MinutosPreFinal));
            partes.Add(estado.CadeadoFechado ? Textos.CelulaCadeadoFechado : Textos.CelulaCadeadoAberto);
            if (estado.PossuiAlteracao && !estado.CadeadoFechado)
            {
                partes.Add(Textos.CelulaBipsMudados);
            }

            if (AvisosDaConfiguracao.PreFinalNaoCabe(estado.Horario, estado.Configuracao))
            {
                partes.Add(Textos.CelulaPreFinalNaoToca);
            }

            return string.Join(" ", partes);
        }
    }
}
