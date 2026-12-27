using System.Collections.Generic;
using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>
    /// Formato do config.json. As secoes sao obrigatorias para que um nome digitado errado seja recusado, em vez de
    /// virar uma grade vazia que apagaria a original na proxima gravacao.
    /// </summary>
    internal sealed class ConfiguracaoDocumento
    {
        /// <summary>Ao aumentar, inclua o passo correspondente em MigradorDeConfiguracao.CriarPadrao.</summary>
        public const int VersaoAtual = 1;

        [JsonProperty(Required = Required.Always)]
        public int Versao { get; set; }

        [JsonProperty(Required = Required.Always)]
        public PadraoGlobalDocumento PadraoGlobal { get; set; }

        [JsonProperty(Required = Required.Always)]
        public AudioDocumento Audio { get; set; }

        [JsonProperty(Required = Required.Always)]
        public List<HorarioDocumento> Horarios { get; set; }
    }
}
