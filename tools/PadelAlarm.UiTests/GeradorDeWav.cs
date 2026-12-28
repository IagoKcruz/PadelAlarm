using System;
using System.IO;
using System.Text;

namespace PadelAlarm.UiTests
{
    /// <summary>Sons de teste quase mudos: o PC pode estar em uso e o app toca em 100%.</summary>
    internal static class GeradorDeWav
    {
        private const int Taxa = 8000;
        private const short Amplitude = 3;

        public static void Gravar(string caminho, double segundos, short bits = 16)
        {
            int bytesPorAmostra = bits / 8;
            int amostras = (int)(Taxa * segundos);
            using (BinaryWriter escritor = new BinaryWriter(File.Create(caminho), Encoding.ASCII))
            {
                escritor.Write(Encoding.ASCII.GetBytes("RIFF"));
                escritor.Write(36 + (amostras * bytesPorAmostra));
                escritor.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                escritor.Write(16);
                escritor.Write((short)1);
                escritor.Write((short)1);
                escritor.Write(Taxa);
                escritor.Write(Taxa * bytesPorAmostra);
                escritor.Write((short)bytesPorAmostra);
                escritor.Write(bits);
                escritor.Write(Encoding.ASCII.GetBytes("data"));
                escritor.Write(amostras * bytesPorAmostra);
                for (int indice = 0; indice < amostras; indice++)
                {
                    short valor = (short)(Amplitude * Math.Sin(indice * 2 * Math.PI * 440 / Taxa));
                    escritor.Write(valor);
                    escritor.Write(new byte[bytesPorAmostra - 2]);
                }
            }
        }
    }
}
