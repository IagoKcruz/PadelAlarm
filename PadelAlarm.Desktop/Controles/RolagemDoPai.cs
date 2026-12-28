using System;
using System.Drawing;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>A roda do mouse sobre um controle travado rola a tela, em vez de mudar o valor dele.</summary>
    internal static class RolagemDoPai
    {
        public static void Rolar(Control origem, MouseEventArgs argumentos)
        {
            for (Control pai = origem.Parent; pai != null; pai = pai.Parent)
            {
                ScrollableControl rolavel = pai as ScrollableControl;
                if (rolavel != null && rolavel.AutoScroll && rolavel.VerticalScroll.Visible)
                {
                    Mover(rolavel, argumentos.Delta);
                    break;
                }
            }

            HandledMouseEventArgs tratavel = argumentos as HandledMouseEventArgs;
            if (tratavel != null)
            {
                tratavel.Handled = true;
            }
        }

        public static void Mover(ScrollableControl rolavel, int delta)
        {
            // O AutoScrollPosition devolve valores negativos e espera receber positivos.
            Point atual = rolavel.AutoScrollPosition;
            rolavel.AutoScrollPosition = new Point(-atual.X, Math.Max(0, -atual.Y - delta));
        }
    }
}
