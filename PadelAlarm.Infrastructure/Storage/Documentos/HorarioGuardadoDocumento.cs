using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>Periodo e minutos que a celula mostrava quando o cadeado foi fechado.</summary>
    internal sealed class HorarioGuardadoDocumento
    {
        [JsonProperty(Required = Required.Always)]
        public string Inicio { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Fim { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int MinutosPreFinal { get; set; }
    }
}
