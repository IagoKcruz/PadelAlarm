using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O que tocou e quando, do mais novo para o mais antigo.</summary>
    internal sealed class TelaDeLog : TelaBase
    {
        private const int IntervaloDeLeituraEmMilissegundos = 10000;

        private readonly IRegistroDeBips _registro;
        private readonly IRelogio _relogio;
        private readonly DateTimePicker _data = new DateTimePicker { Format = DateTimePickerFormat.Long, Width = 270 };
        private readonly ListView _lista;
        private readonly Label _vazio;
        private readonly Timer _timer = new Timer { Interval = IntervaloDeLeituraEmMilissegundos };

        private IReadOnlyList<string> _linhas = new string[0];

        public TelaDeLog(IRegistroDeBips registro, IRelogio relogio, IMensageiro mensageiro)
            : base(mensageiro)
        {
            _registro = registro;
            _relogio = relogio;
            _data.Value = relogio.Agora.Date;

            _lista = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                ShowItemToolTips = true
            };
            _lista.Columns.Add("Hora", 80);
            _lista.Columns.Add("Situação", 100);
            _lista.Columns.Add("O que aconteceu", 600);
            _lista.ClientSizeChanged += (remetente, argumentos) => AjustarColuna();

            _vazio = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(12, 0, 0, 0) };

            FlowLayoutPanel barra = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4) };
            barra.Controls.Add(CriarBotao("Dia anterior", () => _data.Value = _data.Value.AddDays(-1)));
            _data.Anchor = AnchorStyles.Left;
            barra.Controls.Add(_data);
            barra.Controls.Add(CriarBotao("Próximo dia", () => _data.Value = _data.Value.AddDays(1)));
            barra.Controls.Add(CriarBotao("Hoje", () => _data.Value = _relogio.Agora.Date));
            barra.Controls.Add(_vazio);

            Controls.Add(_lista);
            Controls.Add(barra);

            _data.ValueChanged += (remetente, argumentos) => Atualizar();
            _timer.Tick += (remetente, argumentos) => Atualizar();
            VisibleChanged += (remetente, argumentos) => _timer.Enabled = Visible;
        }

        internal int Quantidade
        {
            get { return _lista.Items.Count; }
        }

        public override void Atualizar()
        {
            IReadOnlyList<string> linhas = _registro.LerDia(_data.Value.Date);
            _vazio.Text = linhas.Count == 0 ? "Nenhum registro neste dia." : string.Empty;
            if (linhas.SequenceEqual(_linhas))
            {
                return;
            }

            _linhas = linhas;
            _lista.BeginUpdate();
            _lista.Items.Clear();
            _lista.Items.AddRange(linhas.Reverse().Select(CriarItem).ToArray());
            _lista.EndUpdate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }

        private static Button CriarBotao(string texto, Action acao)
        {
            Button botao = Aparencia.CriarBotao(texto);
            botao.Click += (remetente, argumentos) => acao();
            return botao;
        }

        private static ListViewItem CriarItem(string texto)
        {
            LinhaDoLog linha = LinhaDoLog.Interpretar(texto);
            return new ListViewItem(new[] { linha.Hora, linha.Situacao, linha.Descricao })
            {
                ToolTipText = linha.Descricao,
                ForeColor = linha.Tocou ? Aparencia.Ligado : linha.Falhou ? Aparencia.Travado : Aparencia.TextoDeAviso
            };
        }

        private void AjustarColuna()
        {
            int restante = _lista.ClientSize.Width - _lista.Columns[0].Width - _lista.Columns[1].Width;
            if (restante > 0 && _lista.Columns[2].Width != restante)
            {
                _lista.Columns[2].Width = restante;
            }
        }
    }
}
