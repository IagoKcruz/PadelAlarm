using System.IO;

namespace PadelAlarm.Core.Application
{
    /// <summary>Unico lugar que conhece a disposicao dos arquivos ao lado do executavel.</summary>
    public sealed class CaminhosDoApp
    {
        public CaminhosDoApp(string pastaBase)
        {
            PastaBase = pastaBase;
        }

        public string PastaBase { get; }

        public string ArquivoDeConfiguracao
        {
            get { return Path.Combine(PastaBase, "config.json"); }
        }

        public string PastaSons
        {
            get { return Path.Combine(PastaBase, "sons"); }
        }

        public string PastaLogs
        {
            get { return Path.Combine(PastaBase, "logs"); }
        }
    }
}
