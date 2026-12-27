using System;
using System.IO;
using NAudio.Wave;

namespace PadelAlarm.Tests.Audio
{
    internal sealed class PastaTemporaria : IDisposable
    {
        public PastaTemporaria()
        {
            Base = Path.Combine(Path.GetTempPath(), "PadelAlarm-" + Guid.NewGuid().ToString("N"));
            Sons = Path.Combine(Base, "sons");
            Directory.CreateDirectory(Sons);
        }

        public string Base { get; }

        public string Sons { get; }

        public string CriarArquivo(string nome)
        {
            string arquivo = Path.Combine(Sons, nome);
            File.WriteAllText(arquivo, "isto nao e audio");
            return arquivo;
        }

        public string CriarWav(string nome, WaveFormat formato, double segundos)
        {
            string arquivo = Path.Combine(Sons, nome);
            using (WaveFileWriter escritor = new WaveFileWriter(arquivo, formato))
            {
                int quadros = (int)(formato.SampleRate * segundos);
                byte[] dados = new byte[quadros * formato.BlockAlign];
                escritor.Write(dados, 0, dados.Length);
            }

            return arquivo;
        }

        public void Dispose()
        {
            Directory.Delete(Base, true);
        }
    }
}
