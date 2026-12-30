using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Controles;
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
        private readonly ListaDeRegistros _lista = new ListaDeRegistros { Dock = DockStyle.Fill };
        private readonly Label _vazio;
        private readonly Timer _timer = new Timer { Interval = IntervaloDeLeituraEmMilissegundos };

        private IReadOnlyList<string> _linhas = Array.Empty<string>();

        public TelaDeLog(IRegistroDeBips registro, IRelogio relogio, IMensageiro mensageiro, ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            _registro = registro;
            _relogio = relogio;
            _data.Value = relogio.Agora.Date;
            _data.AccessibleName = Textos.LeitorDataDoRegistro;
            _lista.AccessibleName = Textos.LeitorRegistroDoDia;

            _lista.Columns.Add(Textos.RegistroColunaHora, 80);
            _lista.Columns.Add(Textos.RegistroColunaSituacao, 110);
            _lista.Columns.Add(Textos.RegistroColunaTexto, 600);
            _lista.ClientSizeChanged += (remetente, argumentos) => AjustarColuna();

            _vazio = new Label { Name = "SituacaoDoRegistro", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(12, 0, 0, 0), ForeColor = Aparencia.TextoSecundario };

            FlowLayoutPanel barra = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 8) };
            barra.Controls.Add(CriarBotao(Textos.RegistroDiaAnterior, () => _data.Value = _data.Value.AddDays(-1)));
            _data.Anchor = AnchorStyles.Left;
            barra.Controls.Add(_data);
            barra.Controls.Add(CriarBotao(Textos.RegistroProximoDia, () => _data.Value = _data.Value.AddDays(1)));
            barra.Controls.Add(CriarBotao(Textos.RegistroHoje, () => _data.Value = _relogio.Agora.Date));
            barra.Controls.Add(_vazio);

            Cartao cartao = new Cartao { Dock = DockStyle.Fill, Padding = new Padding(12, 10, 8, 10) };
            cartao.Controls.Add(_lista);
            Controls.Add(cartao);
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
            _vazio.Text = linhas.Count == 0 ? Textos.RegistroVazio : string.Empty;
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
            Color textoDoQueNaoTocou = linha.Falhou ? Aparencia.Perigo : Aparencia.TextoDeAviso;
            Color fundoDoQueNaoTocou = linha.Falhou ? Aparencia.FundoDePerigo : Aparencia.FundoDeAviso;
            return new ListViewItem(new[] { linha.Hora, linha.Situacao, linha.Descricao })
            {
                ToolTipText = linha.Descricao,
                ForeColor = linha.Tocou ? Aparencia.LigadoSobMouse : textoDoQueNaoTocou,
                BackColor = linha.Tocou ? Aparencia.FundoLigado : fundoDoQueNaoTocou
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
