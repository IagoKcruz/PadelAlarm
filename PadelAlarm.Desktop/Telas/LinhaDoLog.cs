using System.Text.RegularExpressions;

namespace PadelAlarm.Desktop.Telas
{
    internal sealed class LinhaDoLog
    {
        private static readonly Regex Formato =
            new Regex(@"^(\d{2}:\d{2}:\d{2})  (TOCOU|NAO TOCOU|FALHA)\s+(.*)$", RegexOptions.CultureInvariant);

        private LinhaDoLog(string hora, string situacao, string descricao)
        {
            Hora = hora;
            Situacao = situacao;
            Descricao = descricao;
        }

        public string Hora { get; }

        public string Situacao { get; }

        public string Descricao { get; }

        public bool Tocou
        {
            get { return Situacao == "TOCOU"; }
        }

        public bool Falhou
        {
            get { return Situacao == "FALHA"; }
        }

        /// <summary>Uma linha fora do formato (arquivo editado a mao) aparece inteira na descricao.</summary>
        public static LinhaDoLog Interpretar(string linha)
        {
            Match partes = Formato.Match(linha);
            return partes.Success
                ? new LinhaDoLog(
                    partes.Groups[1].Value,
                    partes.Groups[2].Value == "NAO TOCOU" ? "NÃO TOCOU" : partes.Groups[2].Value,
                    partes.Groups[3].Value)
                : new LinhaDoLog(string.Empty, string.Empty, linha);
        }
    }
}
