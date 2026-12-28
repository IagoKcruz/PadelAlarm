using System.Threading.Tasks;

namespace PadelAlarm.Core.Application
{
    /// <summary>Coloca sons do usuario em CaminhosDoApp.PastaSons. Pode ser chamado de qualquer thread.</summary>
    public interface ICadastroDeSons
    {
        /// <summary>
        /// Valida o arquivo decodificando-o inteiro, sem emitir som, e o copia para a pasta de sons. Arquivo invalido
        /// ou inacessivel nao lanca excecao: volta como Recusado, com a mensagem pronta para a tela. Quando a situacao
        /// for NomeJaExiste nada foi copiado; repita a chamada com Substituir ou Renomear.
        /// </summary>
        Task<ResultadoDoCadastroDeSom> AdicionarAsync(string arquivoDeOrigem, AcaoParaNomeExistente acao);
    }
}
