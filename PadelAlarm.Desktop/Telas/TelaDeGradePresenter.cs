using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Decide o que a aba Grade mostra e o que cada clique dela faz.</summary>
    internal sealed class TelaDeGradePresenter
    {
        private readonly ITelaDeGradeView _view;
        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IRelogio _relogio;
        private readonly AcoesDeEdicao _edicao;
        private readonly MontadorDaMatriz _montador;

        private IReadOnlyList<LinhaDaMatriz> _linhas = Array.Empty<LinhaDaMatriz>();

        public TelaDeGradePresenter(
            ITelaDeGradeView view,
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IRelogio relogio,
            IMensageiro mensageiro,
            ModoEdicao modoEdicao)
        {
            _view = view;
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _relogio = relogio;
            _edicao = new AcoesDeEdicao(mensageiro, modoEdicao, Atualizar);
            _montador = new MontadorDaMatriz(configuracaoService, gradeService);

            modoEdicao.Alterado += (remetente, argumentos) => MostrarModo();
        }

        public void Atualizar()
        {
            _linhas = _montador.Montar();
            DateTime agora = _relogio.Agora;
            _view.MostrarGrade(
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
                _view.MostrarNoMeio(ocorrencia.HorarioId);
            }
        }

        /// <summary>Clique, tecla ou leitor de tela em uma parte da grade.</summary>
        public void Acionar(AlvoDaMatriz alvo)
        {
            _edicao.SeEditando(() =>
            {
                _view.MostrarResultado(string.Empty);
                switch (alvo.Elemento)
                {
                    case ElementoDaMatriz.Dia:
                    case ElementoDaMatriz.Manha:
                    case ElementoDaMatriz.Tarde:
                        AlternarBloco(alvo.Dia.Value, alvo.Elemento);
                        break;
                    case ElementoDaMatriz.Menu:
                        AbrirMenu(_linhas[alvo.Linha], alvo.Dia.Value);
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

        /// <param name="anterior">O horario do dia antes de o dialogo abrir.</param>
        public static string DescreverHorarioDoDia(Horario anterior, EstadoDaCelula atual, DiaDaSemana dia)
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

        private void MostrarModo()
        {
            _view.MostrarModo(_edicao.Ligado);
            if (!_edicao.Ligado)
            {
                _view.FecharMenu();
            }
        }

        private void AlternarBip(LinhaDaMatriz linha, DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            // Pela metade, o checkbox de todos conta como desmarcado: o clique liga os dois.
            bool ligado = !MarcacaoDaCelula.EstaMarcado(elemento, linha.Estados[dia].Configuracao);
            int horarioId = linha.Horario.Id;
            switch (elemento)
            {
                case ElementoDaMatriz.BipFinal:
                    _edicao.Tentar(() => _gradeService.DefinirBipDaCelula(horarioId, dia, TipoBip.Final, ligado));
                    break;
                case ElementoDaMatriz.BipPreFinal:
                    _edicao.Tentar(() => _gradeService.DefinirBipDaCelula(horarioId, dia, TipoBip.PreFinal, ligado));
                    break;
                default:
                    _edicao.Tentar(() => _gradeService.DefinirTodosOsBipsDaCelula(horarioId, dia, ligado));
                    break;
            }
        }

        private void AlternarCadeado(LinhaDaMatriz linha, DiaDaSemana dia)
        {
            EstadoDaCelula estado = linha.Estados[dia];
            bool fechar = !estado.CadeadoFechado;
            if (_edicao.Tentar(() => _gradeService.DefinirCadeado(linha.Horario.Id, dia, fechar)))
            {
                string celula = NomesDeDias.Obter(dia) + " " + estado.Horario;
                string aberto = estado.PossuiAlteracao ? Textos.CadeadoAbertoDesfez : Textos.CadeadoAbertoSemMudanca;
                _view.MostrarResultado(Modelo.Preencher(fechar ? Textos.CadeadoFechou : aberto, celula));
            }
        }

        private void AlternarBloco(DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            PeriodoDoDia? periodo = BotaoDoCabecalho.ObterPeriodo(elemento);
            string bloco = Modelo.Preencher(ObterModeloDoBloco(periodo), NomesDeDias.Obter(dia));
            if (!MontadorDaMatriz.PossuiHorario(_linhas, dia, periodo))
            {
                _view.MostrarResultado(Modelo.Preencher(Textos.BlocoSemHorario, bloco));
                return;
            }

            bool reativar = MontadorDaMatriz.EstaDesativado(_linhas, dia, periodo);
            ResultadoDoLote resultado = null;
            if (_edicao.Tentar(() => resultado = Alternar(dia, periodo, reativar)))
            {
                if (resultado.TudoTravado)
                {
                    _view.MostrarResultado(Modelo.Preencher(Textos.BlocoTodoTravado, bloco));
                    return;
                }

                int desligados = reativar
                    ? MontadorDaMatriz.ContarDesligadosPorHeranca(_montador.Montar(), dia, periodo)
                    : 0;
                _view.MostrarResultado(DescreverMudanca(bloco, reativar, resultado.Travadas, desligados));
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

        /// <summary>Os itens guardam a celula de quando o menu abriu.</summary>
        private void AbrirMenu(LinhaDaMatriz linha, DiaDaSemana dia)
        {
            EstadoDaCelula estado = linha.Estados[dia];
            _view.MostrarMenu(new MenuDaCelula(
                NomesDeDias.Obter(dia) + ", " + estado.Horario,
                Modelo.Preencher(Textos.MenuMudarPeriodo, NomesDeDias.ObterComPreposicao(dia)),
                Modelo.Preencher(Textos.MenuVoltarAoMolde, linha.Horario),
                estado.DifereDoMolde,
                () => _edicao.SeEditando(() => AbrirHorarioDoDia(estado.Horario, dia)),
                () => _edicao.SeEditando(() => AbrirDialogoDoBip(linha.Horario.Id, dia)),
                () => _edicao.SeEditando(() => VoltarAoMolde(linha.Horario, dia))));
        }

        private void VoltarAoMolde(Horario molde, DiaDaSemana dia)
        {
            if (_edicao.Tentar(() => _gradeService.VoltarAoMolde(molde.Id, dia)))
            {
                _view.MostrarResultado(Modelo.Preencher(Textos.DiaVoltouAoMolde, NomesDeDias.Obter(dia), molde));
            }
        }

        private void AbrirHorarioDoDia(Horario horario, DiaDaSemana dia)
        {
            if (_gradeService.ObterEstadoDaCelula(horario.Id, dia).CadeadoFechado)
            {
                _edicao.Mensageiro.Informar(DescricaoDeErro.DescreverTravada(horario, new[] { dia }));
                return;
            }

            if (_view.MostrarDialogoDeHorario(horario, dia))
            {
                _view.MostrarResultado(DescreverHorarioDoDia(
                    horario, _gradeService.ObterEstadoDaCelula(horario.Id, dia), dia));
            }
        }

        private void AbrirDialogoDoBip(int horarioId, DiaDaSemana dia)
        {
            string ondeAplicou = _view.MostrarDialogoDoBip(horarioId, dia);
            if (ondeAplicou != null)
            {
                _view.MostrarResultado(Modelo.Preencher(Textos.BipsGravados, ondeAplicou));
            }
        }
    }
}
