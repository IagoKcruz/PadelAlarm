namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Bloco da configuracao geral: barrinha do volume da musica.</summary>
    internal interface IVolumeView
    {
        int Volume { get; set; }

        void MostrarValorDoVolume(string valor);

        void MostrarSituacaoDoVolume(string situacao);
    }
}
