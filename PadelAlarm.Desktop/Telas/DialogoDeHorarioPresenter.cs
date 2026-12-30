using System;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Decide o que o DialogoDeHorario mostra e grava.</summary>
    internal sealed class DialogoDeHorarioPresenter
    {
        private static readonly TimeSpan DuracaoHabitual = new TimeSpan(1, 15, 0);
        private static readonly TimeSpan PrimeiroInicio = new TimeSpan(6, 0, 0);

        private readonly IDialogoDeHorarioView _view;
        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IMensageiro _mensageiro;
        private readonly Horario _horario;
        private readonly DiaDaSemana? _dia;

        /// <param name="horario">Null para cadastrar horarios novos. Com dia, o horario que vale naquele dia.</param>
        /// <param name="dia">Null para mexer no molde.</param>
        public DialogoDeHorarioPresenter(
            IDialogoDeHorarioView view,
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IMensageiro mensageiro,
            Horario horario,
            DiaDaSemana? dia)
        {
            _view = view;
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _mensageiro = mensageiro;
            _horario = horario;
            _dia = dia;
        }

        public string Titulo
        {
            get
            {
                if (_horario == null)
                {
                    return Textos.AdicionarHorario;
                }

                return _dia.HasValue
                    ? Modelo.Preencher(
                        Textos.TituloAlterarHorarioNoDia, _horario, NomesDeDias.ObterComPreposicao(_dia.Value))
                    : Modelo.Preencher(Textos.TituloAlterarHorario, _horario);
            }
        }

        public string TextoDeConfirmar
        {
            get { return _horario == null ? Textos.Adicionar : Textos.Salvar; }
        }

        public string TextoDeFechar
        {
            get { return _horario == null ? Textos.Concluir : Textos.Cancelar; }
        }

        public bool Gravou { get; private set; }

        /// <summary>So ao alterar o molde: os dias que o cadeado deixou de fora.</summary>
        public ResultadoDoLote ResultadoNosDias { get; private set; }

        /// <summary>Chamado pela janela depois de criar os campos.</summary>
        public void Iniciar()
        {
            if (_horario == null)
            {
                Horario ultimo = _configuracaoService.Atual.Grade.Horarios.LastOrDefault();
                _view.MostrarPeriodo(ultimo?.Fim ?? PrimeiroInicio, ultimo?.Duracao ?? DuracaoHabitual);
            }
            else
            {
                _view.MostrarPeriodo(_horario.Inicio, _horario.Duracao);
            }

            Validar();
        }

        /// <summary>Chamado a cada mudanca de hora, para o usuario ver o conflito antes de confirmar.</summary>
        public void Validar()
        {
            string problema = ObterProblema();
            _view.MostrarSituacao(problema ?? DescreverPeriodoLivre(), problema == null);
        }

        public void Confirmar()
        {
            try
            {
                if (_horario == null)
                {
                    Adicionar();
                }
                else
                {
                    Alterar();
                }
            }
            catch (Exception falha)
            {
                _mensageiro.Informar(DescricaoDeErro.Descrever(falha));
            }
        }

        /// <summary>Continua aberto, ja com o proximo periodo: a grade e cadastrada em sequencia.</summary>
        private void Adicionar()
        {
            Horario novo = _gradeService.AdicionarHorario(_view.Inicio, _view.Fim);
            Gravou = true;
            _view.MostrarPeriodo(novo.Fim, novo.Duracao);

            string problema = ObterProblema();
            _view.MostrarSituacao(
                Modelo.Preencher(Textos.HorarioAdicionado, novo) + " " + (problema ?? DescreverPeriodoLivre()),
                problema == null);
        }

        private void Alterar()
        {
            if (_dia.HasValue)
            {
                _gradeService.AlterarHorarioNoDia(_horario.Id, _dia.Value, _view.Inicio, _view.Fim);
            }
            else
            {
                ResultadoNosDias = _gradeService.AtualizarHorario(_horario.Id, _view.Inicio, _view.Fim);
            }

            Gravou = true;
            _view.Fechar();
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

        /// <summary>Devolve null se o periodo puder ser gravado.</summary>
        private string ObterProblema()
        {
            try
            {
                ConflitoDeHorario conflito = ObterConflito(_view.Inicio, _view.Fim);
                return conflito == null ? null : DescricaoDeErro.DescreverConflito(conflito);
            }
            catch (ArgumentException falha)
            {
                return DescricaoDeErro.Descrever(falha);
            }
        }

        private ConflitoDeHorario ObterConflito(TimeSpan inicio, TimeSpan fim)
        {
            return _dia.HasValue
                ? _gradeService.ObterConflitoNoDia(_horario.Id, _dia.Value, inicio, fim)
                : _gradeService.ObterConflito(inicio, fim, _horario?.Id);
        }
    }
}
