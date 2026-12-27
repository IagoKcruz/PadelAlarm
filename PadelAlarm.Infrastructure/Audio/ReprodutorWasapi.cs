namespace PadelAlarm.Infrastructure.Audio
{
    internal sealed class ReprodutorWasapi : IReprodutorDeSom
    {
        public IReproducaoDeSom Preparar(string arquivo, string dispositivoId)
        {
            return new ReproducaoWasapi(arquivo, dispositivoId);
        }
    }
}
