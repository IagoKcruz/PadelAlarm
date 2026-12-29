using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// A atualizacao do programa so alcanca os sons ao lado do executavel. Aqui eles seguem para a pasta alternativa, com
    /// a mesma regra do empacotar.ps1: so e trocado o som que ainda for identico a um de fabrica.
    /// </summary>
    internal static class SonsDaAlternativa
    {
        /// <summary>Nunca lanca: um som que nao pode ser copiado nao impede a abertura.</summary>
        public static void Atualizar(CaminhosDoApp doExecutavel, CaminhosDoApp alternativa)
        {
            string[] deFabrica = Array.Empty<string>();
            string[] novos = Array.Empty<string>();
            ArquivoAtomico.TentarSemLancar(() =>
            {
                if (File.Exists(doExecutavel.ListaDeSonsDeFabrica))
                {
                    deFabrica = File.ReadAllLines(doExecutavel.ListaDeSonsDeFabrica);
                }
            });
            ArquivoAtomico.TentarSemLancar(() =>
            {
                if (Directory.Exists(doExecutavel.PastaSons))
                {
                    novos = Directory.GetFiles(doExecutavel.PastaSons)
                        .Where(arquivo => arquivo != doExecutavel.ListaDeSonsDeFabrica)
                        .ToArray();
                }
            });

            foreach (string novo in novos)
            {
                string destino = Path.Combine(alternativa.PastaSons, Path.GetFileName(novo));
                ArquivoAtomico.TentarSemLancar(() =>
                {
                    if (!File.Exists(destino) || EhDeFabricaEMudou(destino, novo, deFabrica))
                    {
                        ArquivoAtomico.Gravar(destino, File.ReadAllBytes(novo));
                    }
                });
            }
        }

        private static bool EhDeFabricaEMudou(string atual, string novo, string[] deFabrica)
        {
            string hash = CalcularHash(atual);
            string nome = Path.GetFileName(atual);
            return deFabrica.Any(linha =>
                    linha.StartsWith(hash, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(linha.Substring(hash.Length).Trim(), nome, StringComparison.OrdinalIgnoreCase))
                && hash != CalcularHash(novo);
        }

        private static string CalcularHash(string arquivo)
        {
            using (SHA256 resumo = SHA256.Create())
            {
                return BitConverter.ToString(resumo.ComputeHash(File.ReadAllBytes(arquivo))).Replace("-", string.Empty);
            }
        }
    }
}
