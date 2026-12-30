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

        /// <summary>
        /// So existe com o cadeado fechado. Travada sem este campo vem de arquivo anterior a ele, e fica com o que mostrar
        /// ao ser carregada.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public HorarioGuardadoDocumento GuardadoPeloCadeado { get; set; }

        /// <summary>
        /// Ausente significa que o dia segue o horario do molde. Com o cadeado fechado, espera ele abrir para valer.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public HorarioProprioDocumento HorarioProprio { get; set; }
    }
}
