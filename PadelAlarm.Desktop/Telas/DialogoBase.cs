using System;
using System.Drawing;
using System.Windows.Forms;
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
            Padding = new Padding(16);

            TableLayoutPanel estrutura = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Location = new Point(16, 16)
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
                Margin = new Padding(3, 12, 3, 3)
            };
            estrutura.Controls.Add(Conteudo, 0, 0);
            estrutura.Controls.Add(_botoes, 0, 1);
            Controls.Add(estrutura);
        }

        protected FlowLayoutPanel Conteudo { get; }

        protected Button AdicionarBotao(string texto, Action acao = null)
        {
            Button botao = Aparencia.CriarBotao(texto);
            if (acao != null)
            {
                botao.Click += (remetente, argumentos) => acao();
            }

            _botoes.Controls.Add(botao);
            return botao;
        }
    }
}
