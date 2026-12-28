using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>So grava o que foi alterado; escrever null nas dezenas de celulas esconderia as que importam.</summary>
    [JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
    internal sealed class CelulaDocumento
    {
        public bool CadeadoFechado { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? PreFinalLigado { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? FinalLigado { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ExpiraEm { get; set; }

        /// <summary>Ausente significa que o dia segue o horario do molde.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public HorarioProprioDocumento HorarioProprio { get; set; }
    }
}
