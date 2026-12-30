using System;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O que o menu dos 3 pontinhos mostra em uma celula, e o que cada item faz.</summary>
    internal sealed class MenuDaCelula
    {
        public MenuDaCelula(
            string titulo,
            string textoDeMudarPeriodo,
            string textoDeVoltarAoMolde,
            bool podeVoltarAoMolde,
            Action mudarPeriodo,
            Action configurarBips,
            Action voltarAoMolde)
        {
            Titulo = titulo;
            TextoDeMudarPeriodo = textoDeMudarPeriodo;
            TextoDeVoltarAoMolde = textoDeVoltarAoMolde;
            PodeVoltarAoMolde = podeVoltarAoMolde;
            MudarPeriodo = mudarPeriodo;
            ConfigurarBips = configurarBips;
            VoltarAoMolde = voltarAoMolde;
        }

        public string Titulo { get; }

        public string TextoDeMudarPeriodo { get; }

        public string TextoDeVoltarAoMolde { get; }

        public bool PodeVoltarAoMolde { get; }

        public Action MudarPeriodo { get; }

        public Action ConfigurarBips { get; }

        public Action VoltarAoMolde { get; }
    }
}
