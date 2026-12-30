using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Os dois bips de uma celula, com os dois escopos de "aplicar em todos".</summary>
    internal sealed class DialogoDoBip : DialogoBase
    {
        private const int LarguraDoTexto = 400;
        private const int LarguraDaPergunta = 268;

        private readonly IGradeService _gradeService;
        private readonly IMensageiro _mensageiro;
        private readonly Horario _molde;
        private readonly DiaDaSemana _dia;
        private readonly EstadoDaCelula _original;
        private readonly Chave _final;
        private readonly Chave _preFinal;
        private readonly CampoNumerico _minutos;
        private readonly EscolhaSimNao _todosOsDias =
            new EscolhaSimNao(Textos.PerguntaTodosOsDias, LarguraDaPergunta) { Name = "EscopoDias" };

        private readonly EscolhaSimNao _todaAGrade =
            new EscolhaSimNao(Textos.PerguntaTodaAGrade, LarguraDaPergunta) { Name = "EscopoGrade" };

        private readonly Label _jaIncluido;
        private readonly Label _mudancas;
        private readonly Label _onde;
        private ResultadoDoLote _resultado;
        private readonly FlowLayoutPanel _resumo;

        public DialogoDoBip(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IMensageiro mensageiro,
            int horarioId,
            DiaDaSemana dia)
        {
            _gradeService = gradeService;
            _mensageiro = mensageiro;
            _dia = dia;
            _molde = configuracaoService.Atual.Grade.ObterHorario(horarioId);
            _original = gradeService.ObterEstadoDaCelula(horarioId, dia);

            SuspendLayout();
            Text = Modelo.Preencher(Textos.TituloDoDialogoDoBip, NomesDeDias.Obter(dia), _original.Horario);
            Conteudo.Controls.Add(new Label
            {
                Name = "TituloDoDialogo",
                Text = NomesDeDias.Obter(dia) + ", " + _original.Horario,
                AutoSize = true,
                Font = Aparencia.CriarFonteForte(13F),
                Margin = new Padding(3, 0, 3, 8)
            });

            _final = CriarChave(Textos.HabilitarBipFinal, _original.Configuracao.FinalLigado);
            _preFinal = CriarChave(Textos.HabilitarBipPreFinal, _original.Configuracao.PreFinalLigado);
            _minutos = CampoDeMinutos.Criar(_original.Configuracao.MinutosPreFinal);
            FlowLayoutPanel linhaDosMinutos = CampoDeMinutos.CriarLinha(_minutos);
            linhaDosMinutos.Margin = new Padding(0, 2, 0, 14);
            _jaIncluido = CriarTexto("EscopoJaIncluido", LarguraDoTexto);
            _jaIncluido.ForeColor = Aparencia.TextoSecundario;
            _jaIncluido.Text = Textos.EscopoDosDiasJaIncluido;

            _mudancas = CriarTexto("OQueSeraAplicado", LarguraDoTexto - 24);
            _onde = CriarTexto("OndeSeraAplicado", LarguraDoTexto - 24);
            _onde.Font = Aparencia.CriarFonteForte(9F);
            _resumo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                MinimumSize = new Size(LarguraDoTexto, 92),
                Padding = new Padding(9, 8, 9, 8),
                Margin = new Padding(3, 12, 3, 0),
                AccessibleName = Textos.LeitorResumoDaAlteracao
            };
            _resumo.Controls.Add(_mudancas);
            _resumo.Controls.Add(_onde);

            Conteudo.Controls.Add(_final);
            Conteudo.Controls.Add(_preFinal);
            Conteudo.Controls.Add(linhaDosMinutos);
            Conteudo.Controls.Add(_todosOsDias);
            Conteudo.Controls.Add(_todaAGrade);
            Conteudo.Controls.Add(_jaIncluido);
            Conteudo.Controls.Add(_resumo);

            _final.CheckedChanged += (remetente, argumentos) => MostrarResumo();
            _preFinal.CheckedChanged += (remetente, argumentos) => MostrarResumo();
            _minutos.TextChanged += (remetente, argumentos) => MostrarResumo();
            _todosOsDias.Alterada += (remetente, argumentos) => MostrarResumo();
            _todaAGrade.Alterada += (remetente, argumentos) => MostrarResumo();

            AcceptButton = AdicionarBotao(Textos.Salvar, Salvar);
            CancelButton = AdicionarBotao(Textos.Cancelar, Close);
            MostrarResumo();
            ResumeLayout(true);
        }

        public bool Gravou { get; private set; }

        /// <summary>Onde foi gravado e quantas celulas travadas ficaram de fora.</summary>
        public string OndeAplicou
        {
            get { return DescricaoDaAlteracaoDeBip.AcrescentarTravadas(DescreverOnde(CriarAlteracao()), _resultado); }
        }

        internal string Resumo
        {
            get { return _mudancas.Text + " " + _onde.Text; }
        }

        internal bool PrimeiroEscopoDisponivel
        {
            get { return _todosOsDias.Enabled; }
        }

        internal void Preencher(bool finalLigado, bool preFinalLigado, int minutos, bool todosOsDias, bool todaAGrade)
        {
            _final.Checked = finalLigado;
            _preFinal.Checked = preFinalLigado;
            _minutos.Value = minutos;
            _todosOsDias.Sim = todosOsDias;
            _todaAGrade.Sim = todaAGrade;
        }

        internal void Salvar()
        {
            AlteracaoDeBip alteracao = CriarAlteracao();
            try
            {
                if (!alteracao.EstaVazia)
                {
                    _resultado = _gradeService.AplicarBip(_molde.Id, _dia, alteracao);
                    if (_resultado.TudoTravado)
                    {
                        _mensageiro.Informar(Textos.TudoTravadoNadaMudou);
                        return;
                    }

                    Gravou = true;
                }

                Close();
            }
            catch (Exception falha)
            {
                _mensageiro.Informar(DescricaoDeErro.Descrever(falha));
            }
        }

        private static Chave CriarChave(string texto, bool marcada)
        {
            return new Chave { Text = texto, AccessibleName = texto, Checked = marcada };
        }

        private static Label CriarTexto(string nome, int largura)
        {
            return new Label
            {
                Name = nome,
                AutoSize = true,
                MaximumSize = new Size(largura, 0),
                Margin = new Padding(3, 2, 3, 4)
            };
        }

        private AlteracaoDeBip CriarAlteracao()
        {
            return MontadorDeAlteracaoDeBip.Criar(
                _original.Configuracao,
                _final.Checked,
                _preFinal.Checked,
                _minutos.ValorDigitado,
                _todosOsDias.Sim,
                _todaAGrade.Sim);
        }

        private string DescreverOnde(AlteracaoDeBip alteracao)
        {
            return DescricaoDaAlteracaoDeBip.DescreverOnde(alteracao, _molde, _original, _dia);
        }

        private void MostrarResumo()
        {
            AlteracaoDeBip alteracao = CriarAlteracao();
            bool comEscopo = alteracao.AplicarEmTodosOsDias || alteracao.AplicarEmTodaAGrade;
            if (_original.CadeadoFechado && !comEscopo)
            {
                _mudancas.Text = Textos.CelulaTravadaNaoMudara;
                _onde.Text = string.Empty;
            }
            else
            {
                string travadas = DescricaoDaAlteracaoDeBip.DescreverTravadas(
                    _gradeService.PreverEscopo(_molde.Id, alteracao));
                _mudancas.Text = DescricaoDaAlteracaoDeBip.DescreverMudancas(alteracao);
                _onde.Text = (DescreverOnde(alteracao) + " " + travadas).TrimEnd();
            }

            _resumo.BackColor = comEscopo ? Aparencia.FundoDeAviso : Aparencia.FundoSuave;
            _resumo.ForeColor = comEscopo ? Aparencia.TextoDeAviso : Aparencia.Texto;

            _todosOsDias.Enabled = !alteracao.AplicarEmTodaAGrade;
            _jaIncluido.Visible = alteracao.AplicarEmTodaAGrade;
        }
    }
}
