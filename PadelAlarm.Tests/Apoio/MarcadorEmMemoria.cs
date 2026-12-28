using System;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Tests.Apoio
{
    /// <summary>Testes que simulam semanas de ticks fariam milhares de gravacoes em disco com o de verdade.</summary>
    public sealed class MarcadorEmMemoria : IMarcadorDeVerificacao
    {
        private DateTime? _verificadoAte;

        public DateTime? Ler()
        {
            return _verificadoAte;
        }

        public void Gravar(DateTime verificadoAte)
        {
            _verificadoAte = verificadoAte;
        }
    }
}
