using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    internal sealed class AudioDocumento
    {
        /// <summary>Ausente depois de um arquivo com defeito, ate alguem mexer na barrinha.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? VolumeMusica { get; set; }

        public string DispositivoMusicaId { get; set; }

        public string DispositivoBipId { get; set; }
    }
}
