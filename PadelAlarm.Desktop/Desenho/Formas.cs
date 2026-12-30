using System.Drawing;
using System.Drawing.Drawing2D;

namespace PadelAlarm.Desktop.Desenho
{
    /// <summary>Retangulos de cantos arredondados, a base do visual das telas.</summary>
    internal static class Formas
    {
        public static GraphicsPath CriarRetanguloArredondado(RectangleF area, float raio)
        {
            float diametro = raio * 2;
            GraphicsPath caminho = new GraphicsPath();
            caminho.AddArc(area.X, area.Y, diametro, diametro, 180, 90);
            caminho.AddArc(area.Right - diametro, area.Y, diametro, diametro, 270, 90);
            caminho.AddArc(area.Right - diametro, area.Bottom - diametro, diametro, diametro, 0, 90);
            caminho.AddArc(area.X, area.Bottom - diametro, diametro, diametro, 90, 90);
            caminho.CloseFigure();
            return caminho;
        }

        /// <summary>So a borda, por cima do que ja foi desenhado.</summary>
        public static void Contornar(Graphics graphics, RectangleF area, float raio, Pen caneta)
        {
            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF contorno = RectangleF.Inflate(area, -caneta.Width / 2, -caneta.Width / 2);
            using (GraphicsPath caminho = CriarRetanguloArredondado(contorno, raio))
            {
                graphics.DrawPath(caneta, caminho);
            }

            graphics.SmoothingMode = anterior;
        }

        public static void Desenhar(Graphics graphics, RectangleF area, float raio, Color fundo, Color borda)
        {
            using (SolidBrush pincel = new SolidBrush(fundo))
            using (Pen caneta = new Pen(borda))
            {
                Desenhar(graphics, area, raio, pincel, caneta);
            }
        }

        /// <summary>Para quem pinta muito e guarda os pinceis e canetas.</summary>
        public static void Desenhar(Graphics graphics, RectangleF area, float raio, Brush fundo, Pen borda)
        {
            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // Meio pixel para dentro: a borda de 1 pixel cai inteira em um pixel e fica nitida.
            RectangleF contorno = new RectangleF(area.X, area.Y, area.Width - 1, area.Height - 1);
            using (GraphicsPath caminho = CriarRetanguloArredondado(contorno, raio))
            {
                graphics.FillPath(fundo, caminho);
                graphics.DrawPath(borda, caminho);
            }

            graphics.SmoothingMode = anterior;
        }
    }
}
