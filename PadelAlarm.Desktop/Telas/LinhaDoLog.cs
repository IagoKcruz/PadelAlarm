using System.Text.RegularExpressions;

namespace PadelAlarm.Desktop.Telas
{
    internal sealed class LinhaDoLog
    {
        private static readonly Regex Formato =
            new Regex(@"^(\d{2}:\d{2}:\d{2})  (TOCOU|NAO TOCOU|FALHA|AVISO)\s+(.*)$", RegexOptions.CultureInvariant);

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
            if (!partes.Success)
            {
                return new LinhaDoLog(string.Empty, string.Empty, linha);
            }

            string situacao = partes.Groups[2].Value;
            return new LinhaDoLog(
                partes.Groups[1].Value,
                situacao == "NAO TOCOU" ? Textos.RegistroNaoTocou : situacao,
                partes.Groups[3].Value);
        }
    }
}
