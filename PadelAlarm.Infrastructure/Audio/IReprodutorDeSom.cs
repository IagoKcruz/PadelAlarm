namespace PadelAlarm.Infrastructure.Audio
{
    internal interface IReprodutorDeSom
    {
        /// <summary>Abre o arquivo e o dispositivo sem emitir som, para falhar antes de a musica ser abaixada.</summary>
        IReproducaoDeSom Preparar(string arquivo, string dispositivoId);
    }
}
