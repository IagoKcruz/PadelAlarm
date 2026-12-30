using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Um horario na aba de cadastro, com as acoes que valem para ele em todos os dias.</summary>
    internal sealed class LinhaDoCadastro : TableLayoutPanel
    {
        private const int MargemAteOPeriodo = 8;

        private readonly Label _periodo = new Label
        {
            AutoSize = true,
            Font = Aparencia.CriarFonteForte(11F),
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, 12, 0)
        };

        private readonly CaixaDeMarcar _marcar = new CaixaDeMarcar
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom,
            Margin = new Padding(0)
        };

        private readonly Label _bips = CriarTexto();
        private readonly Label _dias = CriarTexto();
        private readonly Botao _alterar = Aparencia.CriarBotao(Textos.Alterar);
        private readonly Botao _restaurar = Aparencia.CriarBotao(Textos.VoltarAoPadraoGlobal);
        private readonly Botao _remover = Aparencia.CriarBotao(Textos.Remover);
        private readonly int _recuo;

        /// <param name="recuo">Espaco a esquerda da linha divisoria, para a caixa de marcar caber sem empurrar o resto.</param>
        public LinhaDoCadastro(int recuo)
        {
            _recuo = recuo;
            Dock = DockStyle.Top;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.White;
            Padding = new Padding(0, 5, 0, 6);
            ColumnCount = 6;

            // Medida, e nao fixa: a linha nasce depois de a janela ter sido ajustada ao DPI. Igual em todas as linhas.
            int larguraDoPeriodo = TextRenderer.MeasureText("00:00-00:00", _periodo.Font).Width;
            ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, recuo + MargemAteOPeriodo));
            ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, larguraDoPeriodo + _periodo.Margin.Horizontal));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            TableLayoutPanel textos = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0)
            };
            textos.Controls.Add(_bips, 0, 0);
            textos.Controls.Add(_dias, 0, 1);

            Controls.Add(_marcar, 0, 0);
            Controls.Add(_periodo, 1, 0);
            Controls.Add(textos, 2, 0);
            Controls.Add(_alterar, 3, 0);
            Controls.Add(_restaurar, 4, 0);
            Controls.Add(_remover, 5, 0);
            foreach (Botao botao in new[] { _alterar, _restaurar, _remover })
            {
                botao.Anchor = AnchorStyles.Right;
            }

            _marcar.CheckedChanged += (remetente, argumentos) => MarcacaoAlterada?.Invoke(this, EventArgs.Empty);
            _alterar.Click += (remetente, argumentos) => Alterar?.Invoke(this, EventArgs.Empty);
            _restaurar.Click += (remetente, argumentos) => Restaurar?.Invoke(this, EventArgs.Empty);
            _remover.Click += (remetente, argumentos) => Remover?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler MarcacaoAlterada;

        public event EventHandler Alterar;

        public event EventHandler Restaurar;

        public event EventHandler Remover;

        public ItemDoCadastro Item { get; private set; }

        /// <summary>Entra no proximo "configurar para os dias da semana".</summary>
        public bool Marcado
        {
            get { return _marcar.Checked; }
            set { _marcar.Checked = value; }
        }

        public void Mostrar(ItemDoCadastro item)
        {
            Item = item;
            string periodo = item.Horario.ToString();
            _periodo.Text = periodo;
            _bips.Text = item.Bips;
            _dias.Text = item.Dias;
            _dias.ForeColor = item.PrecisaDeAtencao ? Aparencia.Perigo : Aparencia.TextoSecundario;
            AccessibleName = Modelo.Preencher(Textos.LeitorHorario, periodo);
            Name = "Horario-" + item.Horario.Id;
            _marcar.Name = "Marcar-" + item.Horario.Id;
            _alterar.Name = "Alterar-" + item.Horario.Id;
            _restaurar.Name = "VoltarAoPadraoGlobal-" + item.Horario.Id;
            _remover.Name = "Remover-" + item.Horario.Id;
            _bips.Name = "Bips-" + item.Horario.Id;
            _dias.Name = "Dias-" + item.Horario.Id;
            _marcar.AccessibleName = Modelo.Preencher(Textos.LeitorMarcarHorario, periodo);
            _alterar.AccessibleName = Modelo.Preencher(Textos.LeitorAlterarHorario, periodo);
            _restaurar.AccessibleName = Modelo.Preencher(Textos.LeitorVoltarAoPadrao, periodo);
            _remover.AccessibleName = Modelo.Preencher(Textos.LeitorRemoverHorario, periodo);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen linha = new Pen(Aparencia.Linha))
            {
                e.Graphics.DrawLine(linha, _recuo, Height - 1, Width, Height - 1);
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Invalidate();
        }

        private static Label CriarTexto()
        {
            return new Label { AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 1, 8, 1) };
        }
    }
}
