using Newtonsoft.Json.Linq;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Um passo de migracao, da VersaoDeOrigem para a seguinte. Trabalha no JSON cru, e nao nas classes de
    /// documento, porque elas so conhecem o formato mais novo.
    /// </summary>
    internal interface IMigracaoDeConfiguracao
    {
        int VersaoDeOrigem { get; }

        /// <summary>Altera o documento no lugar. O campo versao e atualizado pelo migrador.</summary>
        void Aplicar(JObject documento);
    }
}
