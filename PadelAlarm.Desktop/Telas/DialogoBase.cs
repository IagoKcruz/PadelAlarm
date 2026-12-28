using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Janela que se ajusta ao conteudo, com os botoes embaixo a direita.</summary>
    internal class DialogoBase : Form
    {
        private readonly FlowLayoutPanel _botoes;

        protected DialogoBase()
        {
            Font = Aparencia.CriarFonte();
            AutoScaleDimensions = Aparencia.DimensoesDaFonte;
            AutoScaleMode = AutoScaleMode.Font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            BackColor = Color.White;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ForeColor = Aparencia.Texto;
            Padding = new Padding(20);

            TableLayoutPanel estrutura = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Location = new Point(20, 20)
            };
            Conteudo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            _botoes = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(3, 18, 0, 0)
            };
            estrutura.Controls.Add(Conteudo, 0, 0);
            estrutura.Controls.Add(_botoes, 0, 1);
            Controls.Add(estrutura);
        }

        protected FlowLayoutPanel Conteudo { get; }

        protected override void OnLoad(EventArgs e)
        {
            Identificador.Preencher(this);
            base.OnLoad(e);
        }

        /// <summary>O primeiro botao e a acao principal.</summary>
        protected Button AdicionarBotao(string texto, Action acao = null)
        {
            Button botao = Aparencia.CriarBotao(
                texto, _botoes.Controls.Count == 0 ? EstiloDeBotao.Primario : EstiloDeBotao.Secundario);
            if (acao != null)
            {
                botao.Click += (remetente, argumentos) => acao();
            }

            _botoes.Controls.Add(botao);
            return botao;
        }
    }
}
