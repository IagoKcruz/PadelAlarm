using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Desenho
{
    internal static class DesenhoDeCheckBox
    {
        public static void Desenhar(Graphics graphics, Rectangle area, CheckState estado)
        {
            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            float unidade = area.Height / 14F;
            Color cor = estado == CheckState.Unchecked ? Aparencia.TextoSecundario : Aparencia.Ligado;
            using (SolidBrush fundo = new SolidBrush(estado == CheckState.Checked ? cor : Color.White))
            using (SolidBrush marca = new SolidBrush(cor))
            using (Pen borda = new Pen(cor, 1.4F * unidade))
            using (Pen traco = new Pen(Color.White, 2.2F * unidade))
            {
                graphics.FillRectangle(fundo, area);
                graphics.DrawRectangle(borda, area);
                if (estado == CheckState.Checked)
                {
                    graphics.DrawLines(traco, new[]
                    {
                        new PointF(area.X + (3F * unidade), area.Y + (7F * unidade)),
                        new PointF(area.X + (6F * unidade), area.Y + (10F * unidade)),
                        new PointF(area.X + (11.5F * unidade), area.Y + (4F * unidade))
                    });
                }
                else if (estado == CheckState.Indeterminate)
                {
                    graphics.FillRectangle(
                        marca, area.X + (4 * unidade), area.Y + (4 * unidade), 6 * unidade, 6 * unidade);
                }
            }

            graphics.SmoothingMode = anterior;
        }
    }
}
