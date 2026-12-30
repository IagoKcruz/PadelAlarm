using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace PadelAlarm.Medidor
{
    internal static class Comparador
    {
        /// <summary>Codigo 0 so se todas as imagens existirem dos dois lados e forem iguais pixel a pixel.</summary>
        public static int Executar(string antes, string depois, string pastaDasDiferencas)
        {
            string[] nomes = Directory.GetFiles(antes, "*.png").Concat(Directory.GetFiles(depois, "*.png"))
                .Select(Path.GetFileName).Distinct().OrderBy(nome => nome, StringComparer.Ordinal).ToArray();
            int diferentes = 0;
            foreach (string nome in nomes)
            {
                string resultado = Comparar(Path.Combine(antes, nome), Path.Combine(depois, nome), pastaDasDiferencas, nome);
                if (resultado != null)
                {
                    diferentes++;
                    Console.WriteLine("DIFERENTE  " + nome + ": " + resultado);
                }
            }

            Console.WriteLine(nomes.Length + " imagens, " + diferentes + " diferentes");
            return nomes.Length > 0 && diferentes == 0 ? 0 : 1;
        }

        /// <returns>Null se forem iguais.</returns>
        public static string Comparar(string antes, string depois, string pasta, string nome)
        {
            if (!File.Exists(antes) || !File.Exists(depois))
            {
                return File.Exists(antes) ? "sumiu" : "nova";
            }

            using (Bitmap primeira = new Bitmap(antes))
            using (Bitmap segunda = new Bitmap(depois))
            {
                if (primeira.Size != segunda.Size)
                {
                    return "tamanho " + primeira.Size + " virou " + segunda.Size;
                }

                int[] a = Ler(primeira);
                int[] b = Ler(segunda);
                int largura = primeira.Width;
                int total = 0;
                Rectangle area = Rectangle.Empty;
                int[] mapa = new int[a.Length];
                for (int indice = 0; indice < a.Length; indice++)
                {
                    bool igual = a[indice] == b[indice];
                    mapa[indice] = igual ? Clarear(b[indice]) : unchecked((int)0xFFFF0000);
                    if (!igual)
                    {
                        Rectangle ponto = new Rectangle(indice % largura, indice / largura, 1, 1);
                        area = total++ == 0 ? ponto : Rectangle.Union(area, ponto);
                    }
                }

                if (total == 0)
                {
                    return null;
                }

                if (pasta != null)
                {
                    Directory.CreateDirectory(pasta);
                    Gravar(mapa, primeira.Size, Path.Combine(pasta, nome));
                }

                return total + " pixels, em " + area;
            }
        }

        private static int Clarear(int cor)
        {
            Color original = Color.FromArgb(cor);
            return Color.FromArgb(255, 170 + (original.R / 3), 170 + (original.G / 3), 170 + (original.B / 3)).ToArgb();
        }

        private static int[] Ler(Bitmap imagem)
        {
            BitmapData dados = imagem.LockBits(new Rectangle(Point.Empty, imagem.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            int[] pixels = new int[imagem.Width * imagem.Height];
            Marshal.Copy(dados.Scan0, pixels, 0, pixels.Length);
            imagem.UnlockBits(dados);
            return pixels;
        }

        private static void Gravar(int[] pixels, Size tamanho, string arquivo)
        {
            using (Bitmap imagem = new Bitmap(tamanho.Width, tamanho.Height, PixelFormat.Format32bppRgb))
            {
                BitmapData dados = imagem.LockBits(new Rectangle(Point.Empty, tamanho), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                Marshal.Copy(pixels, 0, dados.Scan0, pixels.Length);
                imagem.UnlockBits(dados);
                imagem.Save(arquivo, ImageFormat.Png);
            }
        }
    }
}
