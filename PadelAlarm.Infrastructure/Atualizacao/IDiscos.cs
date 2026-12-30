namespace PadelAlarm.Infrastructure.Atualizacao
{
    internal interface IDiscos
    {
        /// <summary>
        /// Verdadeiro so se o arquivo ficaria num disco fixo do PC, pronto para uso: ai, nao encontra-lo prova que ele nao
        /// existe. Pendrive, unidade de rede e unidade que nao esta no PC dao falso.
        /// </summary>
        bool EhFixoEPronto(string arquivo);
    }
}
