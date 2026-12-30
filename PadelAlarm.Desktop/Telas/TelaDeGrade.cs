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
            _menuDaCelula.AccessibleName = Textos.LeitorOpcoesDaCelula;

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
                string aberto = estado.PossuiAlteracao ? Textos.CadeadoAbertoDesfez : Textos.CadeadoAbertoSemMudanca;
                MostrarResultado(Modelo.Preencher(fechar ? Textos.CadeadoFechou : aberto, celula));
            }
        }

        private void AlternarBloco(DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            PeriodoDoDia? periodo = BotaoDoCabecalho.ObterPeriodo(elemento);
            string bloco = Modelo.Preencher(ObterModeloDoBloco(periodo), NomesDeDias.Obter(dia));
            if (!MontadorDaMatriz.PossuiHorario(_linhas, dia, periodo))
            {
                MostrarResultado(Modelo.Preencher(Textos.BlocoSemHorario, bloco));
                return;
            }

            bool reativar = MontadorDaMatriz.EstaDesativado(_linhas, dia, periodo);
            ResultadoDoLote resultado = null;
            if (Tentar(() => resultado = Alternar(dia, periodo, reativar)))
            {
                if (resultado.TudoTravado)
                {
                    MostrarResultado(Modelo.Preencher(Textos.BlocoTodoTravado, bloco));
                    return;
                }

                int desligados = reativar
                    ? MontadorDaMatriz.ContarDesligadosPorHeranca(_montador.Montar(), dia, periodo)
                    : 0;
                MostrarResultado(DescreverMudanca(bloco, reativar, resultado.Travadas, desligados));
            }
        }

        private static string ObterModeloDoBloco(PeriodoDoDia? periodo)
        {
            if (periodo.HasValue)
            {
                return periodo.Value == PeriodoDoDia.Manha ? Textos.BlocoManha : Textos.BlocoTarde;
            }

            return Textos.BlocoDiaInteiro;
        }

        private ResultadoDoLote Alternar(DiaDaSemana dia, PeriodoDoDia? periodo, bool reativar)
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
            string texto = Modelo.Preencher(reativado ? Textos.BlocoReativado : Textos.BlocoDesativado, bloco);
            if (desligados > 0)
            {
                texto = desligados == 1
                    ? Modelo.Preencher(Textos.BlocoReativadoComUmDesligado, bloco)
                    : Modelo.Preencher(Textos.BlocoReativadoComDesligados, bloco, desligados);
            }

            if (travadas == 0)
            {
                return texto;
            }

            return texto + " " + (travadas == 1
                ? Textos.AtencaoUmTravado
                : Modelo.Preencher(Textos.AtencaoTravados, travadas));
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
                Modelo.Preencher(Textos.MenuMudarPeriodo, NomesDeDias.ObterComPreposicao(dia)),
                Textos.LeitorMudarPeriodo,
                () => AbrirHorarioDoDia(estado.Horario, dia));
            AdicionarItem(
                Textos.MenuConfigurarBips,
                Textos.LeitorConfigurarBips,
                () => AbrirDialogoDoBip(linha.Horario.Id, dia));
            _menuDaCelula.Items.Add(new ToolStripSeparator());
            AdicionarItem(
                Modelo.Preencher(Textos.MenuVoltarAoMolde, linha.Horario),
                Textos.VoltarAoMolde,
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
                MostrarResultado(Modelo.Preencher(Textos.DiaVoltouAoMolde, NomesDeDias.Obter(dia), molde));
            }
        }

        private void AbrirHorarioDoDia(Horario horario, DiaDaSemana dia)
        {
            if (_gradeService.ObterEstadoDaCelula(horario.Id, dia).CadeadoFechado)
            {
                Mensageiro.Informar(DescricaoDeErro.DescreverTravada(horario, new[] { dia }));
                return;
            }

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
                return Modelo.Preencher(Textos.HorarioDoDiaContinua, nome, atual.Horario);
            }

            return atual.DifereDoMolde && atual.Excecao.PossuiPeriodo
                ? Modelo.Preencher(Textos.HorarioDoDiaAlterado, nome)
                : Modelo.Preencher(Textos.HorarioDoDiaIgualAoMolde, nome, atual.Horario);
        }

        private void AbrirDialogoDoBip(int horarioId, DiaDaSemana dia)
        {
            using (DialogoDoBip dialogo =
                new DialogoDoBip(_gradeService, _configuracaoService, Mensageiro, horarioId, dia))
            {
                MostrarDialogo(dialogo);
                if (dialogo.Gravou)
                {
                    MostrarResultado(Modelo.Preencher(Textos.BipsGravados, dialogo.OndeAplicou));
                }
            }
        }
    }
}
