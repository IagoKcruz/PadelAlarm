namespace PadelAlarm.Desktop.Mensagens
{
    internal interface IMensageiro
    {
        void Informar(string texto);

        bool Confirmar(string pergunta, string textoDoBotao);
    }
}
