using System.Collections.Generic;
using Newtonsoft.Json;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>As celulas ficam dentro do horario: mais facil de ler e impossivel deixar uma celula orfa.</summary>
    internal sealed class HorarioDocumento
    {
        [JsonProperty(Required = Required.Always)]
        public int Id { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Inicio { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Fim { get; set; }

        public bool? PreFinalLigado { get; set; }

        public bool? FinalLigado { get; set; }

        public int? MinutosPreFinal { get; set; }

        /// <summary>Dia ausente significa que o horario ainda nao foi replicado para ele.</summary>
        [JsonProperty(Required = Required.Always)]
        public Dictionary<DiaDaSemana, CelulaDocumento> Dias { get; set; }
    }
}
