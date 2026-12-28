using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>
    /// O que o dia tem de diferente do molde. Campo desconhecido e recusado porque um nome digitado errado sumiria na
    /// proxima gravacao.
    /// </summary>
    [JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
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
