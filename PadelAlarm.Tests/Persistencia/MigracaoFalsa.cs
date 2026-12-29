using System;
using Newtonsoft.Json.Linq;
using PadelAlarm.Infrastructure.Storage;

namespace PadelAlarm.Tests.Persistencia
{
    internal sealed class MigracaoFalsa : IMigracao
    {
        private readonly Action<JObject> _aplicar;

        public MigracaoFalsa(int de, Action<JObject> aplicar)
        {
            De = de;
            _aplicar = aplicar;
        }

        public int De { get; }

        public int Para
        {
            get { return De + 1; }
        }

        public void Aplicar(JObject documento)
        {
            _aplicar(documento);
        }
    }
}
