using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Cadastro de um horario por vez. Ao adicionar, fica aberto ja com o proximo periodo preenchido.
    /// </summary>
    internal sealed class DialogoDeHorario : DialogoBase
    {
        private static readonly TimeSpan DuracaoHabitual = new TimeSpan(1, 15, 0);
        private static readonly TimeSpan PrimeiroInicio = new TimeSpan(6, 0, 0);

        private readonly IGradeService _gradeService;
        private readonly IMensageiro _mensageiro;
        private readonly Horario _horario;
        private readonly DateTimePicker _inicio = CriarCampoDeHora();
        private readonly DateTimePicker _fim = CriarCampoDeHora();
        private readonly Label _situacao;
        private readonly Button _confirmar;

        /// <param name="horario">Null para cadastrar horarios novos.</param>
        public DialogoDeHorario(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IMensageiro mensageiro,
            Horario horario)
        {
            _gradeService = gradeService;
            _mensageiro = mensageiro;
            _horario = horario;

            SuspendLayout();
            Text = horario == null ? "Adicionar horário" : "Alterar horário " + horario;

            FlowLayoutPanel periodo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false
            };
            periodo.Controls.Add(CriarRotulo("Início"));
            periodo.Controls.Add(_inicio);
            periodo.Controls.Add(CriarRotulo("Fim"));
            periodo.Controls.Add(_fim);
            Conteudo.Controls.Add(periodo);

            _situacao = new Label
            {
                AutoSize = false,
                Size = new Size(380, 70),
                Margin = new Padding(3, 8, 3, 3)
            };
            Conteudo.Controls.Add(_situacao);

            _confirmar = AdicionarBotao(horario == null ? "Adicionar" : "Salvar", Confirmar);
            Button fechar = AdicionarBotao(horario == null ? "Concluir" : "Cancelar", Close);
            AcceptButton = _confirmar;
            CancelButton = fechar;

            if (horario == null)
            {
                Horario ultimo = configuracaoService.Atual.Grade.Horarios.LastOrDefault();
                Preencher(ultimo?.Fim ?? PrimeiroInicio, ultimo?.Duracao ?? DuracaoHabitual);
            }
            else
            {
                Preencher(horario.Inicio, horario.Duracao);
            }

            _inicio.ValueChanged += (remetente, argumentos) => Validar(null);
            _fim.ValueChanged += (remetente, argumentos) => Validar(null);
            Validar(null);
            ResumeLayout(true);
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
            try
            {
                if (_horario != null)
                {
                    _gradeService.AtualizarHorario(_horario.Id, ObterHora(_inicio), ObterHora(_fim));
                    Close();
                    return;
                }

                Horario novo = _gradeService.AdicionarHorario(ObterHora(_inicio), ObterHora(_fim));
                Preencher(novo.Fim, novo.Duracao);
                Validar("Horário " + novo + " adicionado. ");
            }
            catch (Exception falha)
            {
                _mensageiro.Informar(DescricaoDeErro.Descrever(falha));
            }
        }

        private static DateTimePicker CriarCampoDeHora()
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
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

        private void Preencher(TimeSpan inicio, TimeSpan duracao)
        {
            DateTime comeco = DateTime.Today + inicio;
            _inicio.Value = comeco;
            _fim.Value = comeco + duracao;
        }

        private void Validar(string anterior)
        {
            string problema = ObterProblema();
            _confirmar.Enabled = problema == null;
            _situacao.ForeColor = problema == null ? Aparencia.TextoSecundario : Aparencia.Travado;
            _situacao.Text = anterior + (problema ?? (_horario == null
                ? "Período livre. Depois do último horário, clique em Concluir e em "
                    + "\"Configurar para os dias da semana\"."
                : "Período livre. A mudança vale para todos os dias."));
        }

        private string ObterProblema()
        {
            try
            {
                TimeSpan inicio = ObterHora(_inicio);
                TimeSpan fim = ObterHora(_fim);
                Horario conflito = _gradeService.ObterConflito(inicio, fim, _horario?.Id);
                return conflito == null
                    ? null
                    : DescricaoDeErro.DescreverConflito(new Horario(0, inicio, fim), conflito);
            }
            catch (ArgumentException falha)
            {
                return DescricaoDeErro.Descrever(falha);
            }
        }
    }
}
