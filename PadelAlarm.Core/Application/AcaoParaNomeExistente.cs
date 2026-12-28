namespace PadelAlarm.Core.Application
{
    public enum AcaoParaNomeExistente
    {
        /// <summary>Nao copia: devolve NomeJaExiste com um nome livre sugerido.</summary>
        Perguntar = 0,

        Substituir = 1,

        /// <summary>Copia com o primeiro nome livre; o nome final vem no resultado.</summary>
        Renomear = 2
    }
}
