using System;
using System.Globalization;
using System.IO;
using System.Text;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Registro
{
    /// <summary>Fica junto dos logs, e nao no config.json, para nao regravar a configuracao a todo momento.</summary>
    public sealed class MarcadorDeVerificacaoEmArquivo : IMarcadorDeVerificacao
    {
        private const string Formato = "yyyy-MM-dd HH:mm:ss.fffffff";

        private readonly string _caminho;

        public MarcadorDeVerificacaoEmArquivo(CaminhosDoApp caminhos)
        {
            _caminho = Path.Combine(caminhos.PastaLogs, "ultima-verificacao.txt");
        }

        public DateTime? Ler()
        {
            try
            {
                if (!File.Exists(_caminho))
                {
                    return null;
                }

                string texto = File.ReadAllText(_caminho, Encoding.ASCII).Trim();
                return DateTime.TryParseExact(
                    texto, Formato, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime momento)
                    ? momento
                    : (DateTime?)null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public void Gravar(DateTime verificadoAte)
        {
            try
            {
                byte[] conteudo = Encoding.ASCII.GetBytes(verificadoAte.ToString(Formato, CultureInfo.InvariantCulture));
                Directory.CreateDirectory(Path.GetDirectoryName(_caminho));

                // Por cima, sem a troca de ArquivoAtomico: ela pode demorar, e esta gravacao vem logo antes do bip. O
                // tamanho e sempre o mesmo, e um conteudo estragado so faz a proxima abertura comecar do zero.
                using (FileStream arquivo =
                    new FileStream(_caminho, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read))
                {
                    arquivo.Write(conteudo, 0, conteudo.Length);
                    arquivo.SetLength(conteudo.Length);
                    arquivo.Flush(true);
                }
            }
            catch (Exception)
            {
                // O contrato proibe lancar: disco cheio nao pode impedir o proximo bip.
            }
        }
    }
}
