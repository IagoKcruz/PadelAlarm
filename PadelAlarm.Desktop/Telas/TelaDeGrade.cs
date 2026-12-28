using System;
using System.Collections.Generic;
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
    internal sealed class TelaDeGrade : TelaBase
    {
        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IRelogio _relogio;
        private readonly MontadorDaMatriz _montador;
        private readonly MatrizDaGrade _matriz = new MatrizDaGrade { Dock = DockStyle.Fill };
        private readonly ContextMenuStrip _menuDoHorario = Aparencia.CriarMenu();
        private readonly Label _resultado;

        private IReadOnlyList<LinhaDaMatriz> _linhas = new LinhaDaMatriz[0];

        public TelaDeGrade(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IRelogio relogio,
            IMensageiro mensageiro)
            : base(mensageiro)
        {
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _relogio = relogio;
            _montador = new MontadorDaMatriz(configuracaoService, gradeService, relogio);

            Button adicionar = Aparencia.CriarBotao("Adicionar horário", EstiloDeBotao.Primario);
            adicionar.Click += (remetente, argumentos) => AbrirCadastro(null);
            Button replicar = Aparencia.CriarBotao("Configurar para os dias da semana");
            replicar.Click += (remetente, argumentos) => ReplicarParaSemana();
            _resultado = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(12, 3, 3, 3),
                ForeColor = Aparencia.TextoSecundario
            };

            FlowLayoutPanel barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 8)
            };
            barra.Controls.Add(adicionar);
            barra.Controls.Add(replicar);
            barra.Controls.Add(_resultado);

            Cartao cartao = new Cartao { Dock = DockStyle.Fill, Padding = new Padding(8, 6, 4, 8) };
            cartao.Controls.Add(_matriz);
            Controls.Add(cartao);
            Controls.Add(barra);
            Controls.Add(new LegendaDaGrade { Dock = DockStyle.Bottom });

            _matriz.AlvoAcionado += (remetente, argumentos) => Acionar(argumentos.Alvo, argumentos.Posicao);
        }

        internal string Resultado
        {
            get { return _resultado.Text; }
        }

        public override void Atualizar()
        {
            _linhas = _montador.Montar();
            _matriz.Mostrar(
                _linhas, MontadorDaMatriz.ObterDiasDesativados(_linhas), Calendario.ObterDia(_relogio.Agora));
        }

        internal void Acionar(AlvoDaMatriz alvo, Point posicao)
        {
            _resultado.Text = string.Empty;
            switch (alvo.Elemento)
            {
                case ElementoDaMatriz.CabecalhoDoDia:
                    AlternarDia(alvo.Dia.Value);
                    break;
                case ElementoDaMatriz.MenuDoHorario:
                    AbrirMenu(_linhas[alvo.Linha].Horario, posicao);
                    break;
                case ElementoDaMatriz.Cadeado:
                    AlternarCadeado(_linhas[alvo.Linha], alvo.Dia.Value);
                    break;
                default:
                    AlternarBip(_linhas[alvo.Linha], alvo.Dia.Value, alvo.Elemento);
                    break;
            }
        }

        internal void ReplicarParaSemana()
        {
            if (Tentar(_gradeService.ReplicarParaSemana))
            {
                _resultado.Text = _linhas.Count == 0
                    ? "Cadastre os horários primeiro."
                    : "Grade configurada de segunda a domingo.";
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menuDoHorario.Dispose();
            }

            base.Dispose(disposing);
        }

        private void AlternarBip(LinhaDaMatriz linha, DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            CheckState marcacao = MarcacaoDaCelula.Obter(elemento, linha.Estados[dia].Configuracao);
            bool ligado = marcacao != CheckState.Checked;
            int horarioId = linha.Horario.Id;
            switch (elemento)
            {
                case ElementoDaMatriz.BipFinal:
                    Tentar(() => _gradeService.DefinirBipDaCelula(horarioId, dia, TipoBip.Final, ligado));
                    break;
                case ElementoDaMatriz.BipPreFinal:
                    Tentar(() => _gradeService.DefinirBipDaCelula(horarioId, dia, TipoBip.PreFinal, ligado));
                    break;
                default:
                    Tentar(() => _gradeService.DefinirTodosOsBipsDaCelula(horarioId, dia, ligado));
                    break;
            }
        }

        private void AlternarCadeado(LinhaDaMatriz linha, DiaDaSemana dia)
        {
            EstadoDaCelula estado = linha.Estados[dia];
            bool fechar = !estado.CadeadoFechado;
            if (Tentar(() => _gradeService.DefinirCadeado(linha.Horario.Id, dia, fechar)))
            {
                string celula = NomesDeDias.Obter(dia) + " " + linha.Horario;
                _resultado.Text = fechar
                    ? "Cadeado fechado: " + celula + " fica assim até você abrir."
                    : "Cadeado aberto: " + celula + (estado.PossuiAlteracao
                        ? " voltou à configuração do horário."
                        : " segue a configuração do horário.");
            }
        }

        private void AlternarDia(DiaDaSemana dia)
        {
            bool reativar = MontadorDaMatriz.ObterDiasDesativados(_linhas).Contains(dia);
            int travadas = 0;
            if (Tentar(() => travadas = reativar ? _gradeService.ReativarDia(dia) : _gradeService.DesativarDia(dia)))
            {
                _resultado.Text = DescreverMudancaDoDia(dia, reativar, travadas);
            }
        }

        private static string DescreverMudancaDoDia(DiaDaSemana dia, bool reativado, int travadas)
        {
            string texto = NomesDeDias.Obter(dia) + (reativado ? ": dia reativado." : ": dia desativado até ele acabar.");
            if (travadas == 0)
            {
                return texto;
            }

            return texto + (travadas == 1
                ? " ATENÇÃO: 1 horário com cadeado fechado não mudou."
                : " ATENÇÃO: " + travadas + " horários com cadeado fechado não mudaram.");
        }

        private void AbrirMenu(Horario horario, Point posicao)
        {
            _menuDoHorario.Items.Clear();
            _menuDoHorario.Items.Add(
                "Configurar o bip pré-final...", null, (remetente, argumentos) => AbrirPreFinal(horario));
            _menuDoHorario.Items.Add(
                "Voltar ao padrão global",
                null,
                (remetente, argumentos) => Tentar(() => _gradeService.RestaurarPadraoDoHorario(horario.Id)));
            _menuDoHorario.Items.Add(new ToolStripSeparator());
            _menuDoHorario.Items.Add("Alterar horário...", null, (remetente, argumentos) => AbrirCadastro(horario));
            _menuDoHorario.Items.Add("Remover horário...", null, (remetente, argumentos) => Remover(horario));
            _menuDoHorario.Show(_matriz, posicao);
        }

        private void AbrirPreFinal(Horario horario)
        {
            using (DialogoDoPreFinal dialogo =
                new DialogoDoPreFinal(_gradeService, _configuracaoService, _relogio, Mensageiro, horario.Id))
            {
                dialogo.ShowDialog(this);
            }
        }

        private void AbrirCadastro(Horario horario)
        {
            using (DialogoDeHorario dialogo =
                new DialogoDeHorario(_gradeService, _configuracaoService, Mensageiro, horario))
            {
                dialogo.ShowDialog(this);
            }
        }

        private void Remover(Horario horario)
        {
            if (Mensageiro.Confirmar(
                "Remover o horário " + horario + " de todos os dias? Os bips dele deixam de tocar.", "Remover"))
            {
                Tentar(() => _gradeService.RemoverHorario(horario.Id));
            }
        }
    }
}
