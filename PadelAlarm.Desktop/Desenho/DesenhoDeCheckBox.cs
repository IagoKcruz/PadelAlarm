using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Desenho
{
    internal static class DesenhoDeCheckBox
    {
        public static void Desenhar(Graphics graphics, Rectangle area, CheckState estado)
        {
            using (PinceisECanetas tintas = new PinceisECanetas())
            {
                Desenhar(graphics, area, estado, tintas);
            }
        }

        public static void Desenhar(Graphics graphics, Rectangle area, CheckState estado, PinceisECanetas tintas)
        {
            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            float unidade = area.Height / 14F;
            Color cor = estado == CheckState.Unchecked ? Aparencia.Destravado : Aparencia.Ligado;
            Formas.Desenhar(
                graphics,
                area,
                3.5F * unidade,
                tintas.ObterPincel(estado == CheckState.Checked ? cor : Color.White),
                tintas.ObterCaneta(cor));
            if (estado == CheckState.Checked)
            {
                graphics.DrawLines(tintas.ObterCaneta(Color.White, 2F * unidade), new[]
                {
                    new PointF(area.X + (3F * unidade), area.Y + (7F * unidade)),
                    new PointF(area.X + (5.8F * unidade), area.Y + (9.8F * unidade)),
                    new PointF(area.X + (10.8F * unidade), area.Y + (4F * unidade))
                });
            }
            else if (estado == CheckState.Indeterminate)
            {
                graphics.FillRectangle(
                    tintas.ObterPincel(cor),
                    area.X + (3.5F * unidade),
                    area.Y + (6 * unidade),
                    7 * unidade,
                    2 * unidade);
            }

            graphics.SmoothingMode = anterior;
        }
    }
}
