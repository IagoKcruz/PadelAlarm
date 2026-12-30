using System;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Telas
{
    internal sealed class TemporizadorDaTela : ITemporizador
    {
        private readonly Timer _timer;

        public TemporizadorDaTela(int milissegundos)
        {
            _timer = new Timer { Interval = milissegundos };
            _timer.Tick += (remetente, argumentos) => Vencer();
        }

        public event EventHandler Venceu;

        public void Reiniciar()
        {
            _timer.Stop();
            _timer.Start();
        }

        public void Parar()
        {
            _timer.Stop();
        }

        public void Dispose()
        {
            _timer.Dispose();
        }

        private void Vencer()
        {
            // Com o botao do mouse apertado o usuario ainda esta arrastando a barrinha.
            if (Control.MouseButtons == MouseButtons.None)
            {
                Venceu?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
