using System;
using System.IO;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Tests.Persistencia
{
    internal sealed class PastaTemporaria : IDisposable
    {
        public PastaTemporaria()
        {
            Caminho = Path.Combine(Path.GetTempPath(), "PadelAlarm.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Caminho);
            Caminhos = new CaminhosDoApp(Caminho);
        }

        public string Caminho { get; }

        public CaminhosDoApp Caminhos { get; }

        public string Config
        {
            get { return Caminhos.ArquivoDeConfiguracao; }
        }

        public void Dispose()
        {
            Directory.Delete(Caminho, true);
        }
    }
}
