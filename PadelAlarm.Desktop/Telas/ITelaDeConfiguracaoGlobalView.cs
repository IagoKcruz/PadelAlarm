namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Um bloco por interface: cada um pode virar um controle proprio sem mudar o presenter dele.</summary>
    internal interface ITelaDeConfiguracaoGlobalView : IMinutagemView, ISonsView, IDispositivosView, IVolumeView
    {
        /// <summary>Trava ou libera os controles, conforme o Modo Edicao.</summary>
        void MostrarTrava();
    }
}
