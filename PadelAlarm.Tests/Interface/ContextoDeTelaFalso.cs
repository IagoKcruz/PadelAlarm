using System;
using System.Collections.Concurrent;
using System.Threading;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Faz o papel da fila de mensagens da janela: guarda o que foi devolvido a thread da tela.</summary>
    internal sealed class ContextoDeTelaFalso : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<Action> _fila = new BlockingCollection<Action>();

        public override void Post(SendOrPostCallback d, object state)
        {
            _fila.Add(() => d(state));
        }

        public void ExecutarProximo()
        {
            Action acao;
            if (!_fila.TryTake(out acao, TimeSpan.FromSeconds(5)))
            {
                throw new InvalidOperationException("Nada voltou para a thread da tela.");
            }

            acao();
        }

        public void Dispose()
        {
            _fila.Dispose();
        }
    }
}
