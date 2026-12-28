namespace PadelAlarm.Desktop.Controles
{
    /// <summary>
    /// Controle que ignora clique, tecla e roda do mouse enquanto o Modo Edicao esta desligado. Nao usa Enabled, que
    /// deixaria a tela cinza e dificil de ler de longe.
    /// </summary>
    internal interface ITravavel
    {
        bool Travado { get; set; }
    }
}
