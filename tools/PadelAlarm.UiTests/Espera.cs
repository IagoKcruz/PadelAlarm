using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Automation;

namespace PadelAlarm.UiTests
{
    internal static class Espera
    {
        private const int Passo = 40;

        /// <summary>Verdadeiro assim que a condicao valer; falso se o limite acabar antes.</summary>
        public static bool Ate(Func<bool> condicao, int limiteEmMilissegundos = 4000)
        {
            Stopwatch relogio = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    if (condicao())
                    {
                        return true;
                    }
                }
                catch (ElementNotAvailableException)
                {
                    // A janela mudou no meio da leitura; a proxima volta le de novo.
                }

                if (relogio.ElapsedMilliseconds > limiteEmMilissegundos)
                {
                    return false;
                }

                Thread.Sleep(Passo);
            }
        }
    }
}
