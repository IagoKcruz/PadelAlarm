using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Uma pergunta com Nao e Sim. Comeca sempre em Nao.</summary>
    internal sealed class EscolhaSimNao : FlowLayoutPanel
    {
        private readonly RadioButton _nao;
        private readonly RadioButton _sim;

        public EscolhaSimNao(string pergunta, int larguraDaPergunta)
        {
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            WrapContents = false;
            Margin = new Padding(0, 2, 0, 2);
            AccessibleName = pergunta;
            AccessibleRole = AccessibleRole.Grouping;

            _nao = new RadioButton
            {
                Text = Textos.Nao,
                AutoSize = true,
                Checked = true,
                AccessibleName = Modelo.Preencher(Textos.LeitorRespostaNao, pergunta)
            };
            _sim = new RadioButton
            {
                Text = Textos.Sim,
                AutoSize = true,
                AccessibleName = Modelo.Preencher(Textos.LeitorRespostaSim, pergunta)
            };
            Controls.Add(new Label
            {
                Text = pergunta,
                AutoSize = false,
                Size = new Size(larguraDaPergunta, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(3, 2, 8, 0)
            });
            Controls.Add(_nao);
            Controls.Add(_sim);
            _sim.CheckedChanged += (remetente, argumentos) => Alterada?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler Alterada;

        public bool Sim
        {
            get
            {
                return _sim.Checked;
            }

            set
            {
                _sim.Checked = value;
                _nao.Checked = !value;
            }
        }
    }
}
