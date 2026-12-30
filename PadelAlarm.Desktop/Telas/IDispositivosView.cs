namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Bloco da configuracao geral: saida da musica e saida dos bips.</summary>
    internal interface IDispositivosView
    {
        void MostrarSaidas(EscolhaDeLista musica, EscolhaDeLista bip);

        /// <param name="alerta">Verdadeiro quando a musica nao vai abaixar.</param>
        void MostrarEfeitoDasSaidas(string efeito, bool alerta);
    }
}
