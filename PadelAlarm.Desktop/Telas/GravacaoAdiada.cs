using System;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Junta varias mudancas seguidas em uma gravacao so, feita quando o usuario para de mexer.</summary>
    internal sealed class GravacaoAdiada : IDisposable
    {
        private readonly Action _gravar;
        private readonly Action _aoVencer;
        private readonly Timer _timer;

        /// <param name="aoVencer">Chamado pelo timer, para quem precisa tratar a falha de GravarAgora.</param>
        public GravacaoAdiada(int milissegundos, Action gravar, Action aoVencer)
        {
            _gravar = gravar;
            _aoVencer = aoVencer;
            _timer = new Timer { Interval = milissegundos };
            _timer.Tick += (remetente, argumentos) => Vencer();
        }

        public bool Pendente { get; private set; }

        public void Agendar()
        {
            Pendente = true;
            _timer.Stop();
            _timer.Start();
        }

        public void GravarAgora()
        {
            if (Pendente)
            {
                Pendente = false;
                _timer.Stop();
                _gravar();
            }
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
                _aoVencer();
            }
        }
    }
}
