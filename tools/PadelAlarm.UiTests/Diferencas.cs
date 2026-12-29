using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>O que mudou entre duas leituras do config.json, no menor lugar possivel.</summary>
    internal static class Diferencas
    {
        /// <summary>Ex.: "3-terca" para uma celula, "3" para o horario do molde, "padraoGlobal" para o resto.</summary>
        public static string Listar(JObject antes, JObject depois)
        {
            List<string> mudancas = new[] { "versao", "versaoDoEsquema", "padraoGlobal", "audio" }
                .Where(secao => !JToken.DeepEquals(antes[secao], depois[secao]))
                .ToList();
            Dictionary<int, JToken> anteriores = antes["horarios"].ToDictionary(horario => (int)horario["id"]);
            Dictionary<int, JToken> atuais = depois["horarios"].ToDictionary(horario => (int)horario["id"]);
            foreach (int id in anteriores.Keys.Union(atuais.Keys).OrderBy(id => id))
            {
                if (!anteriores.ContainsKey(id) || !atuais.ContainsKey(id))
                {
                    mudancas.Add((anteriores.ContainsKey(id) ? "removido " : "novo ") + id);
                    continue;
                }

                if (!JToken.DeepEquals(SemDias(anteriores[id]), SemDias(atuais[id])))
                {
                    mudancas.Add(id.ToString());
                }

                mudancas.AddRange(PastaDeTeste.Dias
                    .Where(dia => !JToken.DeepEquals(anteriores[id]["dias"][dia], atuais[id]["dias"][dia]))
                    .Select(dia => id + "-" + dia));
            }

            return string.Join(" ", mudancas);
        }

        public static string Compactar(JToken trecho)
        {
            return trecho == null ? "ausente" : trecho.ToString(Newtonsoft.Json.Formatting.None).Replace("\"", string.Empty);
        }

        private static JToken SemDias(JToken horario)
        {
            JObject copia = (JObject)horario.DeepClone();
            copia.Remove("dias");
            return copia;
        }
    }
}
