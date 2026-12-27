using System;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Dispara os bips de IGradeService.ObterBips, chama IGradeService.AplicarReset e registra em IRegistroDeBips.
    /// </summary>
    public interface IAgendador : IDisposable
    {
        /// <summary>Disparado depois de tocar, fora da thread da UI: a tela precisa de Invoke.</summary>
        event EventHandler<BipTocadoEventArgs> BipTocado;

        bool Pausado { get; }

        void Iniciar();

        void Parar();

        /// <summary>Os bips vencidos durante a pausa sao descartados. A pausa nao e gravada: reabrir o app retoma.</summary>
        void Pausar();

        void Retomar();
    }
}
