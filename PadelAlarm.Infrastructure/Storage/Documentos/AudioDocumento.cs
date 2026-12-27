using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    internal sealed class AudioDocumento
    {
        [JsonProperty(Required = Required.Always)]
        public int VolumeMusica { get; set; }

        public string DispositivoMusicaId { get; set; }

        public string DispositivoBipId { get; set; }
    }
}
