using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PadelAlarm.Medidor
{
    /// <summary>
    /// Desenho fixo, sem nada do app, do mesmo tipo do que a grade faz (textos e formas arredondadas em um bitmap). O
    /// tempo do app dividido por este tira da conta a oscilacao do processador, que chega a dobrar os milissegundos.
    /// </summary>
    internal sealed class Referencia : IDisposable
    {
        private readonly Bitmap _tela = new Bitmap(1400, 750);
        private readonly Font _fonte = new Font("Segoe UI", 9F);

        public double Medir()
        {
            Stopwatch relogio = Stopwatch.StartNew();
            using (Graphics graphics = Graphics.FromImage(_tela))
            {
                graphics.Clear(Color.White);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for (int item = 0; item < 15; item++)
                {
                    Rectangle area = new Rectangle((item % 10) * 135, (item / 10) * 120, 120, 80);
                    using (GraphicsPath caminho = new GraphicsPath())
                    using (SolidBrush pincel = new SolidBrush(Color.FromArgb(230, 247, 240)))
                    using (Pen caneta = new Pen(Color.FromArgb(5, 135, 95)))
                    {
                        caminho.AddArc(area.X, area.Y, 14, 14, 180, 90);
                        caminho.AddArc(area.Right - 14, area.Y, 14, 14, 270, 90);
                        caminho.AddArc(area.Right - 14, area.Bottom - 14, 14, 14, 0, 90);
                        caminho.AddArc(area.X, area.Bottom - 14, 14, 14, 90, 90);
                        caminho.CloseFigure();
                        graphics.FillPath(pincel, caminho);
                        graphics.DrawPath(caneta, caminho);
                    }

                    TextRenderer.DrawText(graphics, "Referencia", _fonte, area, Color.Black, TextFormatFlags.NoPadding);
                }
            }

            return relogio.Elapsed.TotalMilliseconds;
        }

        public void Dispose()
        {
            _tela.Dispose();
            _fonte.Dispose();
        }
    }
}
