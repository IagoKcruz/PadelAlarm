using System.Drawing;
using System.Drawing.Drawing2D;

namespace PadelAlarm.Desktop.Desenho
{
    /// <summary>Desenhado por codigo: o Windows 7 nao tem fonte com esse simbolo.</summary>
    internal static class DesenhoDeCadeado
    {
        public static void Desenhar(Graphics graphics, RectangleF area, bool fechado)
        {
            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            float unidade = area.Height / 20F;
            RectangleF corpo = new RectangleF(
                area.X + ((area.Width - (14 * unidade)) / 2),
                area.Y + (9 * unidade),
                14 * unidade,
                10.5F * unidade);
            Color cor = fechado ? Aparencia.Travado : Aparencia.Destravado;

            using (GraphicsPath contorno = CriarRetanguloArredondado(corpo, 2 * unidade))
            using (Pen haste = new Pen(cor, (fechado ? 2.8F : 1.8F) * unidade))
            using (SolidBrush preenchimento = new SolidBrush(fechado ? cor : Color.White))
            {
                DesenharHaste(graphics, haste, corpo, unidade, fechado);
                graphics.FillPath(preenchimento, contorno);
                if (fechado)
                {
                    DesenharFechadura(graphics, corpo, unidade);
                }
                else
                {
                    graphics.DrawPath(haste, contorno);
                }
            }

            graphics.SmoothingMode = anterior;
        }

        private static void DesenharHaste(Graphics graphics, Pen haste, RectangleF corpo, float unidade, bool fechado)
        {
            float largura = 8 * unidade;
            float topo = corpo.Y - (7.5F * unidade);

            // Aberto, a haste sai para o lado e uma das pernas fica no ar: a silhueta muda, e nao so a cor.
            float esquerda = corpo.X + ((fechado ? 3F : 9.5F) * unidade);
            float pernaDireita = fechado ? corpo.Y + unidade : corpo.Y - (1.5F * unidade);

            using (GraphicsPath caminho = new GraphicsPath())
            {
                caminho.AddLine(esquerda, corpo.Y + unidade, esquerda, topo + (largura / 2));
                caminho.AddArc(esquerda, topo, largura, largura, 180, 180);
                caminho.AddLine(esquerda + largura, topo + (largura / 2), esquerda + largura, pernaDireita);
                graphics.DrawPath(haste, caminho);
            }
        }

        private static void DesenharFechadura(Graphics graphics, RectangleF corpo, float unidade)
        {
            float centro = corpo.X + (corpo.Width / 2);
            graphics.FillEllipse(
                Brushes.White, centro - (1.7F * unidade), corpo.Y + (2.5F * unidade), 3.4F * unidade, 3.4F * unidade);
            graphics.FillRectangle(
                Brushes.White, centro - (0.8F * unidade), corpo.Y + (5F * unidade), 1.6F * unidade, 3.2F * unidade);
        }

        private static GraphicsPath CriarRetanguloArredondado(RectangleF area, float raio)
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
    }
}
