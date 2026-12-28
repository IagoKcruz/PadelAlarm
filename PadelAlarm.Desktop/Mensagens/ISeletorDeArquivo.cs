namespace PadelAlarm.Desktop.Mensagens
{
    internal interface ISeletorDeArquivo
    {
        /// <summary>Devolve o caminho completo, ou null se o usuario cancelar.</summary>
        string EscolherSom();
    }
}
