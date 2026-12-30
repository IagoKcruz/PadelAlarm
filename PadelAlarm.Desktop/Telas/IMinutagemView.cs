namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Bloco da configuracao geral: bips ligados, minutos do pre-final e quem nao segue o padrao.</summary>
    internal interface IMinutagemView
    {
        /// <summary>O que esta escrito no campo, mesmo no meio da digitacao.</summary>
        int MinutosDigitados { get; }

        void MostrarBipsLigados(bool preFinal, bool final);

        void MostrarMinutos(int minutos);

        /// <summary>Texto vazio esconde o aviso.</summary>
        void MostrarForaDoPadrao(string preFinal, string final);
    }
}
