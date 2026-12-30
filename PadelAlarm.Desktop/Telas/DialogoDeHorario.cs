using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Cadastro de um horario por vez. Ao adicionar, fica aberto ja com o proximo periodo preenchido. Com um dia, muda
    /// o periodo so naquele dia. As decisoes estao no DialogoDeHorarioPresenter.
    /// </summary>
    internal sealed class DialogoDeHorario : DialogoBase, IDialogoDeHorarioView
    {
        private readonly DialogoDeHorarioPresenter _presenter;
        private readonly DateTimePicker _inicio = CriarCampoDeHora(Textos.Inicio);
        private readonly DateTimePicker _fim = CriarCampoDeHora(Textos.Fim);
        private readonly Label _situacao;
        private readonly Button _confirmar;

        /// <param name="horario">Null para cadastrar horarios novos. Com dia, o horario que vale naquele dia.</param>
        /// <param name="dia">Null para mexer no molde.</param>
        public DialogoDeHorario(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IMensageiro mensageiro,
            Horario horario,
            DiaDaSemana? dia = null)
        {
            _presenter = new DialogoDeHorarioPresenter(
                this, gradeService, configuracaoService, mensageiro, horario, dia);

            SuspendLayout();
            Text = _presenter.Titulo;

            FlowLayoutPanel periodo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false
            };
            periodo.Controls.Add(CriarRotulo(Textos.Inicio));
            periodo.Controls.Add(_inicio);
            periodo.Controls.Add(CriarRotulo(Textos.Fim));
            periodo.Controls.Add(_fim);
            Conteudo.Controls.Add(periodo);

            _situacao = new Label
            {
                Name = "SituacaoDoPeriodo",
                AutoSize = false,
                Size = new Size(380, 70),
                Margin = new Padding(3, 8, 3, 3)
            };
            Conteudo.Controls.Add(_situacao);

            _confirmar = AdicionarBotao(_presenter.TextoDeConfirmar, Confirmar);
            Button fechar = AdicionarBotao(_presenter.TextoDeFechar, Close);
            AcceptButton = _confirmar;
            CancelButton = fechar;

            _presenter.Iniciar();
            _inicio.ValueChanged += (remetente, argumentos) => _presenter.Validar();
            _fim.ValueChanged += (remetente, argumentos) => _presenter.Validar();
            ResumeLayout(true);
        }

        public bool Gravou
        {
            get { return _presenter.Gravou; }
        }

        /// <summary>So ao alterar o molde: os dias que o cadeado deixou de fora.</summary>
        public ResultadoDoLote ResultadoNosDias
        {
            get { return _presenter.ResultadoNosDias; }
        }

        TimeSpan IDialogoDeHorarioView.Inicio
        {
            get { return ObterHora(_inicio); }
        }

        TimeSpan IDialogoDeHorarioView.Fim
        {
            get { return ObterHora(_fim); }
        }

        internal bool PodeConfirmar
        {
            get { return _confirmar.Enabled; }
        }

        internal string Situacao
        {
            get { return _situacao.Text; }
        }

        internal void DefinirPeriodo(TimeSpan inicio, TimeSpan fim)
        {
            _inicio.Value = DateTime.Today + inicio;
            _fim.Value = DateTime.Today + fim;
        }

        internal void Confirmar()
        {
            _presenter.Confirmar();
        }

        void IDialogoDeHorarioView.MostrarPeriodo(TimeSpan inicio, TimeSpan duracao)
        {
            DateTime comeco = DateTime.Today + inicio;
            _inicio.Value = comeco;
            _fim.Value = comeco + duracao;
        }

        void IDialogoDeHorarioView.MostrarSituacao(string situacao, bool podeConfirmar)
        {
            _confirmar.Enabled = podeConfirmar;
            _situacao.ForeColor = podeConfirmar ? Aparencia.TextoSecundario : Aparencia.Perigo;
            _situacao.Text = situacao;
        }

        void IDialogoDeHorarioView.Fechar()
        {
            Close();
        }

        private static DateTimePicker CriarCampoDeHora(string nome)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                AccessibleName = nome,
                Width = 76
            };
        }

        private static Label CriarRotulo(string texto)
        {
            return new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 0, 3, 0) };
        }

        private static TimeSpan ObterHora(DateTimePicker campo)
        {
            return new TimeSpan(campo.Value.Hour, campo.Value.Minute, 0);
        }
    }
}
