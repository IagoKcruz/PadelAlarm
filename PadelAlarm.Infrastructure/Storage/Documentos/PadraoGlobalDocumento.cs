using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>Campos obrigatorios: um bool ausente viraria false e calaria o bip sem ninguem perceber.</summary>
    internal sealed class PadraoGlobalDocumento
    {
        [JsonProperty(Required = Required.Always)]
        public bool PreFinalLigado { get; set; }

        [JsonProperty(Required = Required.Always)]
        public bool FinalLigado { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int MinutosPreFinal { get; set; }

        [JsonProperty(Required = Required.AllowNull)]
        public string SomPreFinal { get; set; }

        [JsonProperty(Required = Required.AllowNull)]
        public string SomFinal { get; set; }
    }
}
