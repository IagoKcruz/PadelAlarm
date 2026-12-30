using System;
using Microsoft.Win32;
using PadelAlarm.Infrastructure.Atualizacao;

namespace PadelAlarm.Desktop.Startup
{
    /// <summary>Fica no Desktop porque o netstandard2.0 so acessa o registro do Windows com um pacote a mais.</summary>
    internal sealed class ChaveDeInicioDoWindows : IChaveDeInicio
    {
        internal const string NomeDoValor = "PadelAlarm";
        private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";

        private readonly string _subchave;

        public ChaveDeInicioDoWindows()
            : this(Run)
        {
        }

        internal ChaveDeInicioDoWindows(string subchave)
        {
            _subchave = subchave;
        }

        public string Ler()
        {
            using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(_subchave))
            {
                object valor = chave?.GetValue(NomeDoValor, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (valor == null)
                {
                    return null;
                }

                return chave.GetValueKind(NomeDoValor) == RegistryValueKind.String ? (string)valor : string.Empty;
            }
        }

        public void Gravar(string valor)
        {
            using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(_subchave, true))
            {
                if (chave == null)
                {
                    throw new InvalidOperationException(_subchave);
                }

                chave.SetValue(NomeDoValor, valor, RegistryValueKind.String);
            }
        }
    }
}
