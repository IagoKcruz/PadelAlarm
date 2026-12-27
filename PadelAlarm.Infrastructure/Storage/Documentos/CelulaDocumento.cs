using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>So grava o que foi alterado; escrever null nas dezenas de celulas esconderia as que importam.</summary>
    internal sealed class CelulaDocumento
    {
        public bool CadeadoFechado { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? PreFinalLigado { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? FinalLigado { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string ExpiraEm { get; set; }
    }
}
