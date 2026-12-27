using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Faixa amarela no topo, visivel em todas as abas enquanto houver bip que nao vai tocar.</summary>
    internal sealed class PainelDeAvisos : Panel
    {
        private readonly Label _texto = new Label { AutoSize = true, Location = new Point(10, 6) };

        public PainelDeAvisos()
        {
            BackColor = Aparencia.FundoDeAviso;
            ForeColor = Aparencia.TextoDeAviso;
            Visible = false;
            Controls.Add(_texto);
        }

        public void Mostrar(IReadOnlyList<string> avisos)
        {
            _texto.Text = string.Join(Environment.NewLine, avisos.Select(aviso => "•  " + aviso));
            Visible = avisos.Count > 0;
            AjustarAltura();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            AjustarAltura();
        }

        private void AjustarAltura()
        {
            _texto.MaximumSize = new Size(Math.Max(1, ClientSize.Width - (_texto.Left * 2)), 0);
            Height = _texto.Height + (_texto.Top * 2);
        }
    }
}
