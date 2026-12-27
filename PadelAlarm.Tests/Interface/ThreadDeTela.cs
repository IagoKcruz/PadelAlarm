using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>WinForms exige thread STA; o xunit usa MTA.</summary>
    internal static class ThreadDeTela
    {
        public static void Executar(Action teste)
        {
            Exception falha = null;
            Thread thread = new Thread(() =>
            {
                try
                {
                    teste();
                }
                catch (Exception excecao)
                {
                    falha = excecao;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (falha != null)
            {
                ExceptionDispatchInfo.Capture(falha).Throw();
            }
        }
    }
}
