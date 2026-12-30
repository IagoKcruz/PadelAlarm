using System;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Junta varias mudancas seguidas em uma gravacao so, feita quando o usuario para de mexer.</summary>
    internal sealed class GravacaoAdiada : IDisposable
    {
        private readonly ITemporizador _temporizador;
        private readonly Action _gravar;

        /// <param name="aoVencer">Chamado pelo temporizador, para quem precisa tratar a falha de GravarAgora.</param>
        public GravacaoAdiada(ITemporizador temporizador, Action gravar, Action aoVencer)
        {
            _temporizador = temporizador;
            _gravar = gravar;
            _temporizador.Venceu += (remetente, argumentos) => aoVencer();
        }

        public bool Pendente { get; private set; }

        public void Agendar()
        {
            Pendente = true;
            _temporizador.Reiniciar();
        }

        public void GravarAgora()
        {
            if (Pendente)
            {
                Pendente = false;
                _temporizador.Parar();
                _gravar();
            }
        }

        public void Dispose()
        {
            _temporizador.Dispose();
        }
    }
}
