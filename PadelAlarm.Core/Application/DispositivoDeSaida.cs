namespace PadelAlarm.Core.Application
{
    public sealed class DispositivoDeSaida
    {
        public DispositivoDeSaida(string id, string nome, bool padrao)
        {
            Id = id;
            Nome = nome;
            Padrao = padrao;
        }

        public string Id { get; }

        public string Nome { get; }

        /// <summary>Indica o dispositivo padrao do Windows no momento da listagem.</summary>
        public bool Padrao { get; }
    }
}
