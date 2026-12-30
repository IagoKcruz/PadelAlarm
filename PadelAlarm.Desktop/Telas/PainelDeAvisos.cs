using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Cartao amarelo no topo, visivel em todas as abas enquanto houver bip que nao vai tocar.</summary>
    internal sealed class PainelDeAvisos : Panel
    {
        private readonly Label _texto = new Label { AutoSize = true, Location = new Point(36, 20), BackColor = Aparencia.FundoDeAviso };

        public PainelDeAvisos()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Aparencia.Fundo;
            ForeColor = Aparencia.TextoDeAviso;
            Visible = false;
            Controls.Add(_texto);
        }

        public void Mostrar(IReadOnlyList<string> avisos)
        {
            _texto.Text = string.Join(
                Environment.NewLine, avisos.Select(aviso => Modelo.Preencher(Textos.AvisoComMarcador, aviso)));
            Visible = avisos.Count > 0;
            AjustarAltura();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            AjustarAltura();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            int lateral = _texto.Left * 5 / 9;
            int margem = _texto.Top / 2;
            Rectangle area = Rectangle.FromLTRB(lateral, margem, Width - lateral, Height);
            Formas.Desenhar(
                e.Graphics, area, Font.Height * 0.65F, Aparencia.FundoDeAviso, Aparencia.BordaDeAviso);
        }

        private void AjustarAltura()
        {
            _texto.MaximumSize = new Size(Math.Max(1, ClientSize.Width - (_texto.Left * 2)), 0);
            Height = _texto.Height + (_texto.Top * 3 / 2);
        }
    }
}
