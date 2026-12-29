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

        /// <summary>O que dizer na tela quando a grade ficou de fora do ultimo Carregar; null se foi tudo lido.</summary>
        string AvisoDeLeitura { get; }

        /// <summary>
        /// O ultimo Carregar achou um arquivo que este programa nao sabe ler e que nao pode ser substituido.
        /// </summary>
        bool ArquivoProtegido { get; }

        /// <summary>
        /// Grava de forma atomica; lanca excecao se nao conseguir gravar, e ConfiguracaoProtegidaException sempre que o
        /// arquivo encontrado por Carregar nao puder ser substituido.
        /// </summary>
        void Salvar(ConfiguracaoDoApp configuracao);
    }
}
