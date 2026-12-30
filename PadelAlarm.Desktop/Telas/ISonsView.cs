namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Bloco da configuracao geral: som de cada bip, teste e "Adicionar som".</summary>
    internal interface ISonsView
    {
        /// <summary>A janela pode fechar enquanto um som toca ou e copiado; depois disso nada pode ser mostrado.</summary>
        bool Descartada { get; }

        void MostrarSons(EscolhaDeLista preFinal, EscolhaDeLista final);

        void MostrarBotoesDeTeste(string texto, bool habilitados);

        void MostrarBotaoDeAdicionar(string texto, bool habilitado);

        void MostrarSituacaoDoSom(string situacao);
    }
}
