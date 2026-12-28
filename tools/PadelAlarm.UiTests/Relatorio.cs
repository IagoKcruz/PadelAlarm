using System;
using System.Diagnostics;

namespace PadelAlarm.UiTests
{
    internal sealed class Relatorio
    {
        private readonly Stopwatch _relogio = Stopwatch.StartNew();

        public int Falhas { get; private set; }

        public void Titulo(string texto)
        {
            Console.WriteLine("== " + texto);
        }

        public bool Conferir(string descricao, bool passou, string detalhe = null)
        {
            Falhas += passou ? 0 : 1;
            Console.WriteLine((passou ? "PASSOU  " : "FALHOU  ") + _relogio.Elapsed.TotalSeconds.ToString("00.0") + "s  " + descricao
                + (string.IsNullOrEmpty(detalhe) ? string.Empty : "  [" + detalhe.Replace("\r\n", " / ") + "]"));
            return passou;
        }

        public void Nota(string texto)
        {
            Console.WriteLine("NOTA    " + texto);
        }
    }
}
