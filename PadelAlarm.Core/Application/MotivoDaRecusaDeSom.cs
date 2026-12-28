namespace PadelAlarm.Core.Application
{
    public enum MotivoDaRecusaDeSom
    {
        ArquivoNaoEncontrado = 1,
        ExtensaoNaoAceita = 2,
        ArquivoVazio = 3,
        TamanhoAcimaDoLimite = 4,
        ConteudoNaoCorrespondeAExtensao = 5,
        ArquivoCorrompido = 6,
        CodificacaoNaoAceita = 7,
        BitsNaoAceitos = 8,
        CanaisNaoAceitos = 9,
        TaxaForaDoLimite = 10,
        DuracaoAcimaDoLimite = 11,

        /// <summary>O som a substituir esta tocando agora; o anterior continua intacto.</summary>
        SomEmUso = 12,

        FalhaDeAcesso = 13,

        /// <summary>Windows 7 N ou KN, sem Media Foundation.</summary>
        SemSuporteAMp3 = 14
    }
}
