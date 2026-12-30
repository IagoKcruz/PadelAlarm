using System;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>So vence quando o teste manda.</summary>
    internal sealed class TemporizadorFalso : ITemporizador
    {
        public TemporizadorFalso(int espera)
        {
            Espera = espera;
        }

        public event EventHandler Venceu;

        public int Espera { get; }

        public bool Contando { get; private set; }

        public bool Descartado { get; private set; }

        public void Reiniciar()
        {
            Contando = true;
        }

        public void Parar()
        {
            Contando = false;
        }

        public void Vencer()
        {
            Venceu?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            Descartado = true;
        }
    }
}
