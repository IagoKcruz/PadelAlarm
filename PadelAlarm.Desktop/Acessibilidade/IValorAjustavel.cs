namespace PadelAlarm.Desktop.Acessibilidade
{
    /// <summary>Controle de numero inteiro que o UI Automation pode ler e, com o Modo Edicao ligado, mudar.</summary>
    internal interface IValorAjustavel
    {
        int MenorValor { get; }

        int MaiorValor { get; }

        int ValorAtual { get; }

        bool Travado { get; }

        void Ajustar(int valor);
    }
}
