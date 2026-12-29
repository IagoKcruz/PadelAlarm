using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>O que o dia tem de diferente do molde.</summary>
    internal sealed class HorarioProprioDocumento
    {
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Inicio { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Fim { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? MinutosPreFinal { get; set; }
    }
}
