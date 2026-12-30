using System.Collections.Generic;
using PadelAlarm.Infrastructure.Atualizacao;

namespace PadelAlarm.Tests.Atualizacao
{
    internal sealed class DiscosFalsos : IDiscos
    {
        public bool FixoEPronto { get; set; } = true;

        public List<string> Consultados { get; } = new List<string>();

        public bool EhFixoEPronto(string arquivo)
        {
            Consultados.Add(arquivo);
            return FixoEPronto;
        }
    }
}
