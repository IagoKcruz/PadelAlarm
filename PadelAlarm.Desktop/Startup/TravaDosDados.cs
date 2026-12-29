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
        private readonly Mutex _trava;

        public TravaDosDados(string pasta)
        {
            MutexSecurity seguranca = new MutexSecurity();
            seguranca.AddAccessRule(new MutexAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                MutexRights.FullControl,
                AccessControlType.Allow));
            try
            {
                _trava = new Mutex(false, CriarNome(pasta), out bool criada, seguranca);
                Assumida = criada;
            }
            catch (UnauthorizedAccessException)
            {
                // Existe e nega acesso: e de outra copia.
            }
        }

        public bool Assumida { get; }

        public void Dispose()
        {
            _trava?.Dispose();
        }

        internal static string CriarNome(string pasta)
        {
            return @"Global\" + InstanciaUnica.CriarNome(pasta);
        }
    }
}
