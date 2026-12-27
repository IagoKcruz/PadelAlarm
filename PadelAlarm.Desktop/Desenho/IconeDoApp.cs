using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace PadelAlarm.Desktop.Desenho
{
    /// <summary>Bolinha de padel; pausado, ela perde a cor e ganha o sinal de pausa.</summary>
    internal static class IconeDoApp
    {
        public static Icon Criar(int tamanho, bool pausado)
        {
            using (Bitmap bitmap = new Bitmap(tamanho, tamanho))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    Desenhar(graphics, tamanho, pausado);
                }

                IntPtr identificador = bitmap.GetHicon();
                try
                {
                    using (Icon temporario = Icon.FromHandle(identificador))
                    {
                        return (Icon)temporario.Clone();
                    }
                }
                finally
                {
                    // O Icon.FromHandle nao assume a posse; sem isto cada pausa vazaria um objeto do Windows.
                    DestroyIcon(identificador);
                }
            }
        }

        private static void Desenhar(Graphics graphics, int tamanho, bool pausado)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float unidade = tamanho / 16F;
            RectangleF bola = new RectangleF(unidade, unidade, 14 * unidade, 14 * unidade);
            using (SolidBrush fundo = new SolidBrush(pausado ? Color.Silver : Color.FromArgb(198, 226, 33)))
            using (Pen contorno = new Pen(Color.FromArgb(45, 60, 20), 1.2F * unidade))
            using (SolidBrush pausa = new SolidBrush(Aparencia.Travado))
            {
                graphics.FillEllipse(fundo, bola);
                if (pausado)
                {
                    graphics.FillRectangle(pausa, 4.5F * unidade, 4 * unidade, 2.5F * unidade, 8 * unidade);
                    graphics.FillRectangle(pausa, 9 * unidade, 4 * unidade, 2.5F * unidade, 8 * unidade);
                }
                else
                {
                    using (GraphicsPath recorte = new GraphicsPath())
                    {
                        recorte.AddEllipse(bola);
                        graphics.SetClip(recorte);
                        graphics.DrawEllipse(contorno, -7 * unidade, 2 * unidade, 12 * unidade, 12 * unidade);
                        graphics.DrawEllipse(contorno, 11 * unidade, 2 * unidade, 12 * unidade, 12 * unidade);
                        graphics.ResetClip();
                    }
                }

                graphics.DrawEllipse(contorno, bola);
            }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr identificador);
    }
}
