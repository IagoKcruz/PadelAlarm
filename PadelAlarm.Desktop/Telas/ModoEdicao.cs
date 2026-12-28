using System;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Protecao contra clique sem querer no PC da copa. Nasce desligado e nao e gravado de proposito: o app sempre
    /// abre travado.
    /// </summary>
    internal sealed class ModoEdicao
    {
        /// <summary>Ainda ligado: ultima chance de gravar o que o usuario ja mudou.</summary>
        public event EventHandler Desligando;

        public event EventHandler Alterado;

        public bool Ligado { get; private set; }

        public void Ligar()
        {
            if (!Ligado)
            {
                Ligado = true;
                Alterado?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Desligar()
        {
            if (Ligado)
            {
                Desligando?.Invoke(this, EventArgs.Empty);
                Ligado = false;
                Alterado?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Alternar()
        {
            if (Ligado)
            {
                Desligar();
            }
            else
            {
                Ligar();
            }
        }
    }
}
