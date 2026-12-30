using System;
using System.IO;
using System.Threading;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Operacoes de arquivo que resistem a queda de energia e a travas passageiras. Antivirus e indexador do Windows
    /// costumam segurar por instantes um arquivo recem-gravado, por isso as novas tentativas.
    /// </summary>
    internal static class ArquivoAtomico
    {
        private const int MaximoDeTentativas = 5;
        private const string ExtensaoTemporaria = ".tmp";

        private static readonly TimeSpan EsperaEntreTentativas = TimeSpan.FromMilliseconds(100);

        public static byte[] Ler(string caminho)
        {
            byte[] conteudo = null;
            Tentar(() => conteudo = File.ReadAllBytes(caminho));
            return conteudo;
        }

        /// <param name="antesDeTrocar">
        /// So roda com o conteudo novo ja no disco: com o disco cheio, o arquivo anterior nao sai do lugar.
        /// </param>
        public static void Gravar(string caminho, byte[] conteudo, Action antesDeTrocar = null)
        {
            string temporario = GravarTemporario(caminho, conteudo);
            antesDeTrocar?.Invoke();
            Tentar(() => Trocar(temporario, caminho));
        }

        public static void Mover(string origem, string destino)
        {
            Tentar(() => File.Move(origem, destino));
        }

        /// <summary>Falso se a operacao falhou por acesso, mesmo insistindo.</summary>
        public static bool TentarSemLancar(Action operacao)
        {
            try
            {
                Tentar(operacao);
                return true;
            }
            catch (Exception excecao) when (EhFalhaDeAcesso(excecao))
            {
                return false;
            }
        }

        public static bool EhFalhaDeAcesso(Exception excecao)
        {
            return excecao is IOException || excecao is UnauthorizedAccessException;
        }

        private static string GravarTemporario(string caminho, byte[] conteudo)
        {
            // Na mesma pasta porque a troca so e atomica dentro do mesmo volume.
            string temporario = caminho + ExtensaoTemporaria;
            Directory.CreateDirectory(Path.GetDirectoryName(caminho));
            Tentar(() =>
            {
                using (FileStream arquivo = new FileStream(temporario, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    arquivo.Write(conteudo, 0, conteudo.Length);

                    // Sem forcar ao disco, a troca poderia sobreviver a queda de energia e o conteudo nao.
                    arquivo.Flush(true);
                }
            });
            return temporario;
        }

        private static void Trocar(string temporario, string caminho)
        {
            // File.Replace exige que o destino exista.
            if (File.Exists(caminho))
            {
                File.Replace(temporario, caminho, null, true);
            }
            else
            {
                File.Move(temporario, caminho);
            }
        }

        public static void Tentar(Action operacao)
        {
            for (int tentativa = 1; ; tentativa++)
            {
                try
                {
                    operacao();
                    return;
                }
                catch (Exception excecao) when (EhFalhaDeAcesso(excecao) && tentativa < MaximoDeTentativas)
                {
                    Thread.Sleep(EsperaEntreTentativas);
                }
            }
        }
    }
}
