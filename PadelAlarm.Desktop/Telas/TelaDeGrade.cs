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
        private readonly ContextMenuStrip _menuDaCelula = Aparencia.CriarMenu();

        private IReadOnlyList<LinhaDaMatriz> _linhas = Array.Empty<LinhaDaMatriz>();

        public TelaDeGrade(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IRelogio relogio,
            IMensageiro mensageiro,
            ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _relogio = relogio;
            _montador = new MontadorDaMatriz(configuracaoService, gradeService);
            _menuDaCelula.AccessibleName = "Opções da célula";

            Cartao cartao = new Cartao { Dock = DockStyle.Fill, Padding = new Padding(8, 6, 4, 8) };
            cartao.Controls.Add(_matriz);
            Controls.Add(cartao);

            _matriz.AlvoAcionado += (remetente, argumentos) => Acionar(argumentos.Alvo, argumentos.Posicao);
            modoEdicao.Alterado += (remetente, argumentos) => AplicarModo();
        }

        internal MatrizDaGrade Matriz
        {
            get { return _matriz; }
        }

        internal ToolStripItemCollection ItensDoMenu
        {
            get { return _menuDaCelula.Items; }
        }

        public override void Atualizar()
        {
            _linhas = _montador.Montar();
            DateTime agora = _relogio.Agora;
            _matriz.Mostrar(
                _linhas,
                Calendario.ObterDia(agora),
                HorarioDoMomento.ObterAtual(_configuracaoService.Atual.Grade, agora));
        }

        /// <summary>Leva a rolagem ao horario em andamento ou, no intervalo, ao proximo.</summary>
        public void CentralizarAgora()
        {
            GradeSemanal grade = _configuracaoService.Atual.Grade;
            DateTime agora = _relogio.Agora;
            HorarioNaData ocorrencia =
                HorarioDoMomento.ObterAtual(grade, agora) ?? HorarioDoMomento.ObterProximo(grade, agora);
            if (ocorrencia != null)
            {
                _matriz.Centralizar(ocorrencia.HorarioId);
            }
        }

        public override void Rolar(int delta)
        {
            _matriz.Rolar(delta);
        }

        internal void Acionar(AlvoDaMatriz alvo, Point posicao)
        {
            SeEditando(() =>
            {
                MostrarResultado(string.Empty);
                switch (alvo.Elemento)
                {
                    case ElementoDaMatriz.Dia:
                    case ElementoDaMatriz.Manha:
                    case ElementoDaMatriz.Tarde:
                        AlternarBloco(alvo.Dia.Value, alvo.Elemento);
                        break;
                    case ElementoDaMatriz.Menu:
                        AbrirMenu(_linhas[alvo.Linha], alvo.Dia.Value, posicao);
                        break;
                    case ElementoDaMatriz.Cadeado:
                        AlternarCadeado(_linhas[alvo.Linha], alvo.Dia.Value);
                        break;
                    default:
                        AlternarBip(_linhas[alvo.Linha], alvo.Dia.Value, alvo.Elemento);
                        break;
                }
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menuDaCelula.Dispose();
            }

            base.Dispose(disposing);
        }

        private void AplicarModo()
        {
            _matriz.Editavel = ModoEdicao.Ligado;
            if (!ModoEdicao.Ligado)
            {
                _menuDaCelula.Close();
            }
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
                string celula = NomesDeDias.Obter(dia) + " " + estado.Horario;
                string efeito = estado.PossuiAlteracao
                    ? " voltou à configuração do horário."
                    : " segue a configuração do horário.";
                MostrarResultado(fechar
                    ? "Cadeado fechado: " + celula + " fica assim até você abrir."
                    : "Cadeado aberto: " + celula + efeito);
            }
        }

        private void AlternarBloco(DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            PeriodoDoDia? periodo = BotaoDoCabecalho.ObterPeriodo(elemento);
            string bloco = NomesDeDias.Obter(dia) + (periodo.HasValue
                ? " de " + BotaoDoCabecalho.ObterNome(elemento)
                : ", dia inteiro");
            if (!MontadorDaMatriz.PossuiHorario(_linhas, dia, periodo))
            {
                MostrarResultado(bloco + ": não há horário para desativar.");
                return;
            }

            bool reativar = MontadorDaMatriz.EstaDesativado(_linhas, dia, periodo);
            int travadas = 0;
            if (Tentar(() => travadas = Alternar(dia, periodo, reativar)))
            {
                int desligados = reativar
                    ? MontadorDaMatriz.ContarDesligadosPorHeranca(_montador.Montar(), dia, periodo)
                    : 0;
                MostrarResultado(DescreverMudanca(bloco, reativar, travadas, desligados));
            }
        }

        private int Alternar(DiaDaSemana dia, PeriodoDoDia? periodo, bool reativar)
        {
            if (periodo.HasValue)
            {
                return reativar
                    ? _gradeService.ReativarPeriodo(dia, periodo.Value)
                    : _gradeService.DesativarPeriodo(dia, periodo.Value);
            }

            return reativar ? _gradeService.ReativarDia(dia) : _gradeService.DesativarDia(dia);
        }

        private static string DescreverMudanca(string bloco, bool reativado, int travadas, int desligados)
        {
            string texto = bloco + (reativado ? ": reativado." : ": desativado até o dia acabar.");
            if (desligados > 0)
            {
                texto = bloco + ": não está mais desativado, mas "
                    + (desligados == 1 ? "1 horário continua" : desligados + " horários continuam")
                    + " com bip desligado no próprio horário ou na configuração geral.";
            }

            if (travadas == 0)
            {
                return texto;
            }

            return texto + (travadas == 1
                ? " ATENÇÃO: 1 horário com cadeado fechado não mudou."
                : " ATENÇÃO: " + travadas + " horários com cadeado fechado não mudaram.");
        }

        private void AbrirMenu(LinhaDaMatriz linha, DiaDaSemana dia, Point posicao)
        {
            EstadoDaCelula estado = linha.Estados[dia];
            _menuDaCelula.Items.Clear();
            _menuDaCelula.Items.Add(new ToolStripLabel(NomesDeDias.Obter(dia) + ", " + estado.Horario)
            {
                Name = "CelulaDoMenu",
                ForeColor = Aparencia.TextoSecundario,
                Padding = new Padding(4, 5, 4, 5)
            });
            AdicionarItem(
                "Mudar início e fim só " + NomesDeDias.ObterComPreposicao(dia) + "...",
                "Mudar início e fim neste dia",
                () => AbrirHorarioDoDia(estado.Horario, dia));
            AdicionarItem(
                "Configurar os bips e os minutos...",
                "Configurar os bips",
                () => AbrirDialogoDoBip(linha.Horario.Id, dia));
            _menuDaCelula.Items.Add(new ToolStripSeparator());
            AdicionarItem(
                "Voltar ao molde (" + linha.Horario + ")",
                "Voltar ao molde",
                () => VoltarAoMolde(linha.Horario, dia)).Enabled = estado.DifereDoMolde;
            _menuDaCelula.Show(_matriz, posicao);
        }

        private ToolStripItem AdicionarItem(string texto, string nome, Action acao)
        {
            ToolStripItem item = _menuDaCelula.Items.Add(
                texto, null, (remetente, argumentos) => SeEditando(acao));
            item.AccessibleName = nome;
            return item;
        }

        private void VoltarAoMolde(Horario molde, DiaDaSemana dia)
        {
            if (Tentar(() => _gradeService.VoltarAoMolde(molde.Id, dia)))
            {
                MostrarResultado(NomesDeDias.Obter(dia) + " voltou ao molde: " + molde
                    + ". Os bips ligados e desligados não mudaram.");
            }
        }

        private void AbrirHorarioDoDia(Horario horario, DiaDaSemana dia)
        {
            using (DialogoDeHorario dialogo =
                new DialogoDeHorario(_gradeService, _configuracaoService, Mensageiro, horario, dia))
            {
                MostrarDialogo(dialogo);
                if (dialogo.Gravou)
                {
                    MostrarResultado(DescreverHorarioDoDia(
                        horario, _gradeService.ObterEstadoDaCelula(horario.Id, dia), dia));
                }
            }
        }

        internal static string DescreverHorarioDoDia(Horario anterior, EstadoDaCelula atual, DiaDaSemana dia)
        {
            string nome = NomesDeDias.Obter(dia);
            if (anterior.Inicio == atual.Horario.Inicio && anterior.Fim == atual.Horario.Fim)
            {
                return nome + ": o horário continua " + atual.Horario + ".";
            }

            return atual.DifereDoMolde && atual.Excecao.PossuiPeriodo
                ? nome + ": horário alterado só neste dia, toda semana, até você clicar em \"Voltar ao molde\"."
                : nome + ": o horário voltou a ser o do molde, " + atual.Horario + ".";
        }

        private void AbrirDialogoDoBip(int horarioId, DiaDaSemana dia)
        {
            using (DialogoDoBip dialogo =
                new DialogoDoBip(_gradeService, _configuracaoService, Mensageiro, horarioId, dia))
            {
                MostrarDialogo(dialogo);
                if (dialogo.Gravou)
                {
                    MostrarResultado("Bips gravados. " + dialogo.OndeAplicou);
                }
            }
        }
    }
}
