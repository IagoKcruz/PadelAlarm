using System;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O que o presenter enxerga da janela. Ela so mostra e avisa; quem decide e o presenter.</summary>
    internal interface IDialogoDeHorarioView
    {
        /// <summary>Hora e minuto que estao no campo, sem segundos.</summary>
        TimeSpan Inicio { get; }

        /// <summary>Hora e minuto que estao no campo, sem segundos.</summary>
        TimeSpan Fim { get; }

        void MostrarPeriodo(TimeSpan inicio, TimeSpan duracao);

        /// <param name="podeConfirmar">Falso quando a situacao e um problema a corrigir.</param>
        void MostrarSituacao(string situacao, bool podeConfirmar);

        void Fechar();
    }
}
