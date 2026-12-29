using System.Collections.Generic;
using Newtonsoft.Json;

namespace PadelAlarm.Infrastructure.Storage.Documentos
{
    /// <summary>
    /// Formato do config.json. As secoes sao obrigatorias para que um nome digitado errado seja recusado, em vez de
    /// virar uma grade vazia que apagaria a original na proxima gravacao. Campo criado daqui em diante nao e obrigatorio:
    /// o arquivo antigo, que nao o tem, fica com o valor padrao. Campo desconhecido e ignorado.
    /// </summary>
    internal sealed class ConfiguracaoDocumento
    {
        /// <summary>
        /// Versao do formato do arquivo, e nao do programa. So aumenta quando um dado muda de nome, de lugar ou de
        /// sentido; junto vao a migracao em MigradorDeConfiguracao.CriarPadrao e o exemplo em PadelAlarm.Tests/configs.
        /// </summary>
        public const int VersaoAtual = 3;

        [JsonProperty(Required = Required.Always)]
        public int VersaoDoEsquema { get; set; }

        [JsonProperty(Required = Required.Always)]
        public PadraoGlobalDocumento PadraoGlobal { get; set; }

        [JsonProperty(Required = Required.Always)]
        public AudioDocumento Audio { get; set; }

        [JsonProperty(Required = Required.Always)]
        public List<HorarioDocumento> Horarios { get; set; }
    }
}
