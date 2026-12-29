using System;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// O config.json esta inteiro, mas este programa nao sabe le-lo. Ele fica como esta ate o programa certo ser aberto,
    /// e por isso nada pode ser gravado. A mensagem e escrita para o usuario.
    /// </summary>
    public sealed class ConfiguracaoProtegidaException : InvalidOperationException
    {
        public ConfiguracaoProtegidaException(string message)
            : base(message)
        {
        }

        public ConfiguracaoProtegidaException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
