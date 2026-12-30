using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Cadastro de um horario por vez. Ao adicionar, fica aberto ja com o proximo periodo preenchido. Com um dia, muda
    /// o periodo so naquele dia.
    /// </summary>
    internal sealed class DialogoDeHorario : DialogoBase
    {
        private static readonly TimeSpan DuracaoHabitual = new TimeSpan(1, 15, 0);
        private static readonly TimeSpan PrimeiroInicio = new TimeSpan(6, 0, 0);

        private readonly IGradeService _gradeService;
        private readonly IMensageiro _mensageiro;
        private readonly Horario _horario;
        private readonly DiaDaSemana? _dia;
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
            _gradeService = gradeService;
            _mensageiro = mensageiro;
            _horario = horario;
            _dia = dia;

            SuspendLayout();
            Text = ObterTitulo(horario, dia);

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

            _confirmar = AdicionarBotao(horario == null ? Textos.Adicionar : Textos.Salvar, Confirmar);
            Button fechar = AdicionarBotao(horario == null ? Textos.Concluir : Textos.Cancelar, Close);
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

        public bool Gravou { get; private set; }

        /// <summary>So ao alterar o molde: os dias que o cadeado deixou de fora.</summary>
        public ResultadoDoLote ResultadoNosDias { get; private set; }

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
                    Alterar(ObterHora(_inicio), ObterHora(_fim));
                    Gravou = true;
                    Close();
                    return;
                }

                Horario novo = _gradeService.AdicionarHorario(ObterHora(_inicio), ObterHora(_fim));
                Gravou = true;
                Preencher(novo.Fim, novo.Duracao);
                Validar(Modelo.Preencher(Textos.HorarioAdicionado, novo));
            }
            catch (Exception falha)
            {
                _mensageiro.Informar(DescricaoDeErro.Descrever(falha));
            }
        }

        private static string ObterTitulo(Horario horario, DiaDaSemana? dia)
        {
            if (horario == null)
            {
                return Textos.AdicionarHorario;
            }

            return dia.HasValue
                ? Modelo.Preencher(Textos.TituloAlterarHorarioNoDia, horario, NomesDeDias.ObterComPreposicao(dia.Value))
                : Modelo.Preencher(Textos.TituloAlterarHorario, horario);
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

        private void Alterar(TimeSpan inicio, TimeSpan fim)
        {
            if (_dia.HasValue)
            {
                _gradeService.AlterarHorarioNoDia(_horario.Id, _dia.Value, inicio, fim);
            }
            else
            {
                ResultadoNosDias = _gradeService.AtualizarHorario(_horario.Id, inicio, fim);
            }
        }

        private ConflitoDeHorario ObterConflito(TimeSpan inicio, TimeSpan fim)
        {
            return _dia.HasValue
                ? _gradeService.ObterConflitoNoDia(_horario.Id, _dia.Value, inicio, fim)
                : _gradeService.ObterConflito(inicio, fim, _horario?.Id);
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
            _situacao.ForeColor = problema == null ? Aparencia.TextoSecundario : Aparencia.Perigo;
            string situacao = problema ?? DescreverPeriodoLivre();
            _situacao.Text = anterior == null ? situacao : anterior + " " + situacao;
        }

        private string DescreverPeriodoLivre()
        {
            if (_horario == null)
            {
                return Textos.PeriodoLivreNovo;
            }

            return _dia.HasValue
                ? Modelo.Preencher(Textos.PeriodoLivreNoDia, NomesDeDias.ObterComPreposicao(_dia.Value))
                : Textos.PeriodoLivreNoMolde;
        }

        private string ObterProblema()
        {
            try
            {
                TimeSpan inicio = ObterHora(_inicio);
                TimeSpan fim = ObterHora(_fim);
                ConflitoDeHorario conflito = ObterConflito(inicio, fim);
                return conflito == null
                    ? null
                    : DescricaoDeErro.DescreverConflito(conflito);
            }
            catch (ArgumentException falha)
            {
                return DescricaoDeErro.Descrever(falha);
            }
        }
    }
}
