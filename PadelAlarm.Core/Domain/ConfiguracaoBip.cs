using System;

namespace PadelAlarm.Core.Domain
{
    /// <summary>Configuracao completa dos dois bips: e o padrao global (nivel 1) e tambem o resultado da cascata.</summary>
    public sealed class ConfiguracaoBip
    {
        public const int MinutosPreFinalPadrao = 10;
        public const string SomPreFinalPadrao = "bip-simples.wav";
        public const string SomFinalPadrao = "bip-duplo.wav";

        private const int MinutosPorDia = 24 * 60;

        public ConfiguracaoBip(
            bool preFinalLigado = true,
            bool finalLigado = true,
            int minutosPreFinal = MinutosPreFinalPadrao,
            string somPreFinal = SomPreFinalPadrao,
            string somFinal = SomFinalPadrao)
        {
            ValidarMinutosPreFinal(minutosPreFinal);
            PreFinalLigado = preFinalLigado;
            FinalLigado = finalLigado;
            MinutosPreFinal = minutosPreFinal;
            SomPreFinal = somPreFinal;
            SomFinal = somFinal;
        }

        public bool PreFinalLigado { get; }

        public bool FinalLigado { get; }

        public int MinutosPreFinal { get; }

        /// <summary>Nome do arquivo dentro da pasta de sons, sem caminho.</summary>
        public string SomPreFinal { get; }

        /// <summary>Nome do arquivo dentro da pasta de sons, sem caminho.</summary>
        public string SomFinal { get; }

        public static void ValidarMinutosPreFinal(int minutos)
        {
            if (minutos < 1 || minutos >= MinutosPorDia)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minutos),
                    "Os minutos do pre-final devem estar entre 1 e 1439.");
            }
        }
    }
}
