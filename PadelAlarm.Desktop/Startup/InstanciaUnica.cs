using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace PadelAlarm.Desktop.Startup
{
    /// <summary>
    /// Duas copias abertas da mesma pasta tocariam cada bip em dobro e gravariam o config.json uma por cima da outra.
    /// A segunda pede para a primeira mostrar a janela e encerra. A pasta e a do executavel e, quando for outra, tambem a
    /// dos dados.
    /// </summary>
    internal sealed class InstanciaUnica : IDisposable
    {
        private const int Tentativas = 20;
        private const int QualquerProcesso = -1;

        private readonly string _nome;
        private readonly TimeSpan _esperaPorTentativa;
        private readonly EventWaitHandle _pedido;
        private readonly EventWaitHandle _resposta;
        private readonly bool _negada;
        private Mutex _trava;
        private RegisteredWaitHandle _escuta;

        public InstanciaUnica(string pasta)
            : this(pasta, TimeSpan.FromMilliseconds(250))
        {
        }

        internal InstanciaUnica(string pasta, TimeSpan esperaPorTentativa)
        {
            _nome = CriarNome(pasta);
            _esperaPorTentativa = esperaPorTentativa;
            try
            {
                _pedido = new EventWaitHandle(false, EventResetMode.AutoReset, _nome + "-pedido");
                _resposta = new EventWaitHandle(false, EventResetMode.AutoReset, _nome + "-resposta");
            }
            catch (UnauthorizedAccessException)
            {
                // Ja existem e sao de uma copia aberta como administrador, que esta copia nao consegue chamar.
                _negada = true;
            }
        }

        /// <summary>
        /// Falso quando outra copia ja esta rodando. Insiste por alguns segundos porque a outra pode estar justamente
        /// encerrando: desistir na hora deixaria o clube sem nenhuma.
        /// </summary>
        public bool Assumir()
        {
            try
            {
                return !_negada && TentarAssumir();
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        private bool TentarAssumir()
        {
            for (int tentativa = 0; tentativa < Tentativas; tentativa++)
            {
                Mutex trava = new Mutex(false, _nome, out bool criada);
                if (criada)
                {
                    _trava = trava;
                    return true;
                }

                trava.Dispose();

                // Sem isto o Windows so pisca a janela da primeira na barra de tarefas.
                AllowSetForegroundWindow(QualquerProcesso);
                _pedido.Set();
                if (_resposta.WaitOne(_esperaPorTentativa))
                {
                    return false;
                }
            }

            return false;
        }

        /// <param name="mostrarJanela">Chamado em outra thread. Devolve falso se o programa ja esta encerrando.</param>
        public void Escutar(Func<bool> mostrarJanela)
        {
            _escuta = ThreadPool.RegisterWaitForSingleObject(
                _pedido,
                (estado, esgotou) =>
                {
                    if (mostrarJanela())
                    {
                        _resposta.Set();
                    }
                },
                null,
                Timeout.Infinite,
                false);
        }

        public void Dispose()
        {
            _escuta?.Unregister(null);
            _trava?.Dispose();
            _pedido?.Dispose();
            _resposta?.Dispose();
        }

        /// <summary>O nome de um objeto do Windows nao aceita barra invertida nem passa de 260 letras.</summary>
        internal static string CriarNome(string pasta)
        {
            using (SHA256 resumo = SHA256.Create())
            {
                byte[] bytes = resumo.ComputeHash(Encoding.UTF8.GetBytes(pasta.TrimEnd('\\', '/').ToUpperInvariant()));
                return @"Local\PadelAlarm-" + BitConverter.ToString(bytes).Replace("-", string.Empty);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processoId);
    }
}
