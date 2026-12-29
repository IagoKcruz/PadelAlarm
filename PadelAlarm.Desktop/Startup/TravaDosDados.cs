using System;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;

namespace PadelAlarm.Desktop.Startup
{
    /// <summary>
    /// A pasta alternativa e uma so para o PC inteiro: copias do programa em pastas diferentes, ou em logins diferentes
    /// do Windows, gravariam o mesmo config.json. A InstanciaUnica nao ve nenhum dos dois casos.
    /// </summary>
    internal sealed class TravaDosDados : IDisposable
    {
        private const int Tentativas = 20;

        private readonly string _nome;
        private readonly TimeSpan _esperaPorTentativa;
        private Mutex _trava;

        public TravaDosDados(string pasta)
            : this(pasta, TimeSpan.FromMilliseconds(250))
        {
        }

        internal TravaDosDados(string pasta, TimeSpan esperaPorTentativa)
        {
            _nome = CriarNome(pasta);
            _esperaPorTentativa = esperaPorTentativa;
        }

        /// <summary>Falso quando outra copia usa os dados. Insiste porque a outra pode estar justamente encerrando.</summary>
        public bool Assumir()
        {
            for (int tentativa = 1; !TentarAssumir(); tentativa++)
            {
                if (tentativa == Tentativas)
                {
                    return false;
                }

                Thread.Sleep(_esperaPorTentativa);
            }

            return true;
        }

        public void Dispose()
        {
            _trava?.Dispose();
        }

        internal static string CriarNome(string pasta)
        {
            return @"Global\" + InstanciaUnica.CriarNome(pasta);
        }

        private bool TentarAssumir()
        {
            MutexSecurity seguranca = new MutexSecurity();
            seguranca.AddAccessRule(new MutexAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                MutexRights.FullControl,
                AccessControlType.Allow));
            try
            {
                Mutex trava = new Mutex(false, _nome, out bool criada, seguranca);
                if (criada)
                {
                    _trava = trava;
                    return true;
                }

                // Segurar um objeto recusado impediria qualquer outra copia de assumir depois que a dona encerrar.
                trava.Dispose();
            }
            catch (UnauthorizedAccessException)
            {
                // Existe e nega acesso: e de outra copia.
            }

            return false;
        }
    }
}
