using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Tests.Interface
{
    internal sealed class SeletorDeArquivoFalso : ISeletorDeArquivo
    {
        public string Arquivo { get; set; }

        public int Aberturas { get; private set; }

        public string EscolherSom()
        {
            Aberturas++;
            return Arquivo;
        }
    }
}
