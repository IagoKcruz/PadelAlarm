using System;
using Newtonsoft.Json.Linq;
using PadelAlarm.Infrastructure.Storage;

namespace PadelAlarm.Tests.Persistencia
{
    internal sealed class MigracaoFalsa : IMigracaoDeConfiguracao
    {
        private readonly Action<JObject> _aplicar;

        public MigracaoFalsa(int versaoDeOrigem, Action<JObject> aplicar)
        {
            VersaoDeOrigem = versaoDeOrigem;
            _aplicar = aplicar;
        }

        public int VersaoDeOrigem { get; }

        public void Aplicar(JObject documento)
        {
            _aplicar(documento);
        }
    }
}
