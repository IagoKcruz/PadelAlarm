using System;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Sem janela e sem thread de tela: so o presenter, os services reais e uma view falsa.</summary>
    public class DialogoDeHorarioPresenterTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();
        private readonly MensageiroFalso _mensageiro = new MensageiroFalso();
        private readonly DialogoDeHorarioViewFalsa _view = new DialogoDeHorarioViewFalsa();

        [Fact]
        public void OsTextosDizemSeEstaCadastrandoAlterandoOMoldeOuUmDia()
        {
            DialogoDeHorarioPresenter novo = Criar(null);
            Assert.Equal("Adicionar horário", novo.Titulo);
            Assert.Equal(new[] { "Adicionar", "Concluir" }, new[] { novo.TextoDeConfirmar, novo.TextoDeFechar });

            DialogoDeHorarioPresenter molde = Criar(Primeiro);
            Assert.Equal("Alterar horário 06:00-07:15", molde.Titulo);
            Assert.Equal(new[] { "Salvar", "Cancelar" }, new[] { molde.TextoDeConfirmar, molde.TextoDeFechar });

            Assert.Equal("Alterar horário 06:00-07:15 só na terça", Criar(Primeiro, DiaDaSemana.Terca).Titulo);
        }

        [Fact]
        public void SugereOPeriodoDepoisDoUltimoHorarioComAMesmaDuracao()
        {
            _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("08:30"), CenarioDeGrade.Hora("09:30"));
            Iniciar(null);

            Assert.Equal("09:30-10:30", _view.Periodo);
            Assert.True(_view.PodeConfirmar);
            Assert.Equal(Textos.PeriodoLivreNovo, _view.Situacao);
        }

        [Fact]
        public void ComAGradeVaziaSugereSeisDaManhaComUmaHoraEQuinze()
        {
            _cenario.Grade.RemoverHorario(_cenario.Primeiro);
            _cenario.Grade.RemoverHorario(_cenario.Segundo);
            Iniciar(null);

            Assert.Equal("06:00-07:15", _view.Periodo);
            Assert.True(_view.PodeConfirmar);
        }

        [Fact]
        public void AlterarComecaNoPeriodoAtualQueNaoConflitaConsigoMesmo()
        {
            Iniciar(Primeiro);
            Assert.Equal("06:00-07:15", _view.Periodo);
            Assert.True(_view.PodeConfirmar);
            Assert.Equal(Textos.PeriodoLivreNoMolde, _view.Situacao);

            Iniciar(Primeiro, DiaDaSemana.Terca);
            Assert.True(_view.PodeConfirmar);
            Assert.Contains("na terça", _view.Situacao);
        }

        [Fact]
        public void CadaMudancaDeHoraConfereDeNovo()
        {
            DialogoDeHorarioPresenter presenter = Iniciar(null);

            Mudar(presenter, "07:00", "08:00");
            Assert.False(_view.PodeConfirmar);
            Assert.Contains("06:00-07:15", _view.Situacao);

            Mudar(presenter, "10:00", "10:00");
            Assert.False(_view.PodeConfirmar);
            Assert.NotEmpty(_view.Situacao);
            Assert.DoesNotContain(Environment.NewLine, _view.Situacao);

            Mudar(presenter, "10:00", "11:00");
            Assert.True(_view.PodeConfirmar);
            Assert.Equal(Textos.PeriodoLivreNovo, _view.Situacao);
            Assert.Empty(_mensageiro.Mensagens);
        }

        [Fact]
        public void OConflitoDeUmDiaDizODia()
        {
            DialogoDeHorarioPresenter presenter = Iniciar(Primeiro, DiaDaSemana.Terca);
            Mudar(presenter, "06:00", "07:30");

            Assert.False(_view.PodeConfirmar);
            Assert.Contains("de terça", _view.Situacao);
        }

        [Fact]
        public void AdicionarContinuaAbertoComOProximoPeriodo()
        {
            DialogoDeHorarioPresenter presenter = Iniciar(null);
            presenter.Confirmar();

            Assert.True(presenter.Gravou);
            Assert.False(_view.Fechada);
            Assert.Equal("09:45-11:00", _view.Periodo);
            Assert.True(_view.PodeConfirmar);
            Assert.Equal("Horário 08:30-09:45 adicionado. " + Textos.PeriodoLivreNovo, _view.Situacao);

            presenter.Validar();
            Assert.Equal(Textos.PeriodoLivreNovo, _view.Situacao);

            presenter.Confirmar();
            Assert.Equal(
                new[] { "06:00-07:15", "07:15-08:30", "08:30-09:45", "09:45-11:00" },
                _cenario.Configuracao.Atual.Grade.Horarios.Select(horario => horario.ToString()));
        }

        [Fact]
        public void DepoisDeAdicionarAvisaSeOProximoPeriodoNaoCabe()
        {
            DialogoDeHorarioPresenter presenter = Iniciar(null);
            Mudar(presenter, "04:30", "05:45");
            presenter.Confirmar();

            Assert.Equal("05:45-07:00", _view.Periodo);
            Assert.False(_view.PodeConfirmar);
            Assert.StartsWith("Horário 04:30-05:45 adicionado. ", _view.Situacao);
            Assert.Contains("06:00-07:15", _view.Situacao);
        }

        [Fact]
        public void AlterarOMoldeFechaEDizQuantosDiasOCadeadoSegurou()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Quarta, true);
            DialogoDeHorarioPresenter presenter = Iniciar(Primeiro);
            Mudar(presenter, "06:15", "07:15");
            presenter.Confirmar();

            Assert.True(presenter.Gravou);
            Assert.True(_view.Fechada);
            Assert.Equal(1, presenter.ResultadoNosDias.Travadas);
            Assert.Equal("06:15-07:15", Primeiro.ToString());
        }

        [Fact]
        public void AlterarUmDiaFechaENaoMexeNoMolde()
        {
            DialogoDeHorarioPresenter presenter = Iniciar(Primeiro, DiaDaSemana.Terca);
            Mudar(presenter, "06:15", "07:15");
            presenter.Confirmar();

            Assert.True(presenter.Gravou);
            Assert.True(_view.Fechada);
            Assert.Null(presenter.ResultadoNosDias);
            Assert.Equal("06:00-07:15", Primeiro.ToString());
            Assert.Equal(
                "06:15-07:15",
                _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Terca).Horario.ToString());
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FalhaAoGravarMostraOMotivoEDeixaAberto(bool alterando)
        {
            DialogoDeHorarioPresenter presenter = Iniciar(alterando ? Primeiro : null);
            Mudar(presenter, "10:00", "11:00");
            _cenario.Repository.FalhaAoSalvar = new IOException("em uso");
            presenter.Confirmar();

            Assert.False(presenter.Gravou);
            Assert.False(_view.Fechada);
            Assert.Equal("10:00-11:00", _view.Periodo);
            Assert.StartsWith(Textos.ErroArquivoInacessivel, Assert.Single(_mensageiro.Mensagens));
        }

        private Horario Primeiro
        {
            get { return _cenario.Configuracao.Atual.Grade.ObterHorario(_cenario.Primeiro); }
        }

        private DialogoDeHorarioPresenter Criar(Horario horario, DiaDaSemana? dia = null)
        {
            return new DialogoDeHorarioPresenter(
                _view, _cenario.Grade, _cenario.Configuracao, _mensageiro, horario, dia);
        }

        private DialogoDeHorarioPresenter Iniciar(Horario horario, DiaDaSemana? dia = null)
        {
            DialogoDeHorarioPresenter presenter = Criar(horario, dia);
            presenter.Iniciar();
            return presenter;
        }

        /// <summary>Como a janela faz: o campo muda e ela avisa o presenter.</summary>
        private void Mudar(DialogoDeHorarioPresenter presenter, string inicio, string fim)
        {
            _view.Inicio = CenarioDeGrade.Hora(inicio);
            _view.Fim = CenarioDeGrade.Hora(fim);
            presenter.Validar();
        }
    }
}
