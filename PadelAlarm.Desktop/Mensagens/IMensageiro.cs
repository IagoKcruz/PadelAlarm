namespace PadelAlarm.Desktop.Mensagens
{
    internal interface IMensageiro
    {
        void Informar(string texto);

        bool Confirmar(string pergunta, string textoDoBotao);

        /// <summary>Devolve o indice da opcao, ou null se o usuario cancelar. A primeira e a acao principal.</summary>
        int? Escolher(string pergunta, params string[] opcoes);
    }
}
