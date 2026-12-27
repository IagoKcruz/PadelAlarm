using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// So le e grava. Quem precisa da configuracao usa IConfiguracaoService, que mantem o estado em memoria
    /// e serializa as chamadas a este repositorio.
    /// </summary>
    public interface IConfiguracaoRepository
    {
        /// <summary>Nunca devolve null: arquivo ausente ou corrompido resulta em new ConfiguracaoDoApp().</summary>
        ConfiguracaoDoApp Carregar();

        /// <summary>Grava de forma atomica; lanca excecao se nao conseguir gravar.</summary>
        void Salvar(ConfiguracaoDoApp configuracao);
    }
}
