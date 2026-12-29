using Newtonsoft.Json.Linq;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Um salto do formato do config.json, sempre de uma versao para a seguinte. Trabalha no JSON cru, e nao nas classes
    /// de documento, porque elas so conhecem o formato mais novo.
    /// </summary>
    internal interface IMigracao
    {
        int De { get; }

        int Para { get; }

        /// <summary>Altera o documento no lugar. O numero da versao e atualizado pelo migrador.</summary>
        void Aplicar(JObject documento);
    }
}
