using System;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Avisa na thread da tela quando o usuario parou de mexer.</summary>
    internal interface ITemporizador : IDisposable
    {
        event EventHandler Venceu;

        /// <summary>Comeca a contar do zero.</summary>
        void Reiniciar();

        void Parar();
    }
}
