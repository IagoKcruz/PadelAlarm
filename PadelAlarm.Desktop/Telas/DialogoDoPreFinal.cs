using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Menu de 3 pontinhos: bip pre-final de um horario, com "aplicar em todos: sim/nao".</summary>
    internal sealed class DialogoDoPreFinal : DialogoBase
    {
        private readonly IGradeService _gradeService;
        private readonly IMensageiro _mensageiro;
        private readonly int _horarioId;
        private readonly ConfiguracaoBip _original;
        private readonly CheckBox _ligado;
        private readonly NumericUpDown _minutos;
        private readonly RadioButton _aplicarSim;
        private readonly FlowLayoutPanel _opcoesDeTodos;
        private readonly CheckBox _copiarLigado;
        private readonly CheckBox _copiarMinutos;

        public DialogoDoPreFinal(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IRelogio relogio,
            IMensageiro mensageiro,
            int horarioId)
        {
            _gradeService = gradeService;
            _mensageiro = mensageiro;
            _horarioId = horarioId;
            ConfiguracaoDoApp configuracao = configuracaoService.Atual;
            Horario horario = configuracao.Grade.ObterHorario(horarioId);
            _original = CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, null, relogio.Agora);

            SuspendLayout();
            Text = "Bip pré-final do horário " + horario;

            _ligado = CriarCheckBox("Tocar o bip pré-final de quadra", _original.PreFinalLigado);
            Conteudo.Controls.Add(_ligado);

            _minutos = CampoDeMinutos.Criar(_original.MinutosPreFinal);
            Conteudo.Controls.Add(CampoDeMinutos.CriarLinha(_minutos));

            RadioButton aplicarNao = new RadioButton { Text = "Não", AutoSize = true, Checked = true };
            _aplicarSim = new RadioButton { Text = "Sim", AutoSize = true };
            FlowLayoutPanel aplicar = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 14, 0, 0)
            };
            aplicar.Controls.Add(new Label { Text = "Aplicar em todos?", AutoSize = true, Margin = new Padding(3, 5, 8, 0) });
            aplicar.Controls.Add(aplicarNao);
            aplicar.Controls.Add(_aplicarSim);
            Conteudo.Controls.Add(aplicar);

            _copiarLigado = CriarCheckBox("Aplicar o ligado/desligado", false);
            _copiarMinutos = CriarCheckBox("Aplicar os minutos", false);
            _opcoesDeTodos = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Aparencia.FundoDeAviso,
                Padding = new Padding(12, 10, 12, 8),
                Visible = false
            };
            _opcoesDeTodos.Controls.Add(new Label
            {
                Text = "Vale para todos os horários, em todos os dias, inclusive nas células com cadeado fechado.",
                AutoSize = true,
                MaximumSize = new Size(360, 0),
                ForeColor = Aparencia.TextoDeAviso
            });
            _opcoesDeTodos.Controls.Add(_copiarLigado);
            _opcoesDeTodos.Controls.Add(_copiarMinutos);
            Conteudo.Controls.Add(_opcoesDeTodos);

            _ligado.CheckedChanged += (remetente, argumentos) => _copiarLigado.Checked = MudouLigado;
            _minutos.ValueChanged += (remetente, argumentos) => _copiarMinutos.Checked = MudouMinutos;
            _aplicarSim.CheckedChanged += (remetente, argumentos) => _opcoesDeTodos.Visible = _aplicarSim.Checked;

            AcceptButton = AdicionarBotao("Salvar", Salvar);
            CancelButton = AdicionarBotao("Cancelar", Close);
            ResumeLayout(true);
        }

        private bool MudouLigado
        {
            get { return _ligado.Checked != _original.PreFinalLigado; }
        }

        private bool MudouMinutos
        {
            get { return (int)_minutos.Value != _original.MinutosPreFinal; }
        }

        internal void Preencher(bool ligado, int minutos, bool aplicarEmTodos)
        {
            _ligado.Checked = ligado;
            _minutos.Value = minutos;
            _aplicarSim.Checked = aplicarEmTodos;
        }

        internal void Salvar()
        {
            bool aplicarEmTodos = _aplicarSim.Checked;

            // So vai o que mudou: mandar os dois campos religaria, sem querer, o pre-final das celulas travadas.
            bool enviarLigado = aplicarEmTodos ? _copiarLigado.Checked : MudouLigado;
            bool enviarMinutos = aplicarEmTodos ? _copiarMinutos.Checked : MudouMinutos;
            if (aplicarEmTodos && !enviarLigado && !enviarMinutos)
            {
                _mensageiro.Informar("Marque o que deve ser aplicado em todos: o ligado/desligado, os minutos ou os dois.");
                return;
            }

            try
            {
                if (enviarLigado || enviarMinutos)
                {
                    _gradeService.ConfigurarPreFinal(
                        _horarioId,
                        enviarLigado ? _ligado.Checked : (bool?)null,
                        enviarMinutos ? (int)_minutos.Value : (int?)null,
                        aplicarEmTodos);
                }

                Close();
            }
            catch (Exception falha)
            {
                _mensageiro.Informar(DescricaoDeErro.Descrever(falha));
            }
        }

        private static CheckBox CriarCheckBox(string texto, bool marcado)
        {
            return new Chave { Text = texto, Checked = marcado };
        }
    }
}
