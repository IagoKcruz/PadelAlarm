using System.IO;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Sem janela e sem thread de tela: so o presenter, os services reais e uma view falsa.</summary>
    public class TelaDeGradePresenterTests
    {
        private const DiaDaSemana Terca = DiaDaSemana.Terca;

        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();
        private readonly MensageiroFalso _mensageiro = new MensageiroFalso();
        private readonly ModoEdicao _modoEdicao = new ModoEdicao();
        private readonly TelaDeGradeViewFalsa _view = new TelaDeGradeViewFalsa();

        [Fact]
        public void MostraAGradeDeUmaVezComODiaEOHorarioEmAndamento()
        {
            _cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddHours(6.5);
            Criar();

            Assert.Equal(1, _view.GradesMostradas);
            Assert.Equal(2, _view.Linhas.Count);
            Assert.Equal(DiaDaSemana.Segunda, _view.Hoje);
            Assert.Equal(_cenario.Primeiro, _view.EmAndamento.HorarioId);
        }

        [Fact]
        public void CentralizaNoHorarioEmAndamentoOuNoProximo()
        {
            TelaDeGradePresenter presenter = Criar();

            _cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddHours(7.5);
            presenter.CentralizarAgora();
            _cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddHours(20);
            presenter.CentralizarAgora();

            Assert.Equal(new[] { _cenario.Segundo, _cenario.Primeiro }, _view.NoMeio);
        }

        [Fact]
        public void SemHorarioNosDiasNaoCentraliza()
        {
            _cenario.Grade.RemoverHorario(_cenario.Primeiro);
            _cenario.Grade.RemoverHorario(_cenario.Segundo);
            Criar().CentralizarAgora();

            Assert.Empty(_view.NoMeio);
        }

        [Fact]
        public void SemOModoEdicaoOCliqueNaoFazNada()
        {
            TelaDeGradePresenter presenter = Criar(false);
            int gravacoes = _cenario.Repository.QuantidadeDeGravacoes;

            Clicar(presenter, ElementoDaMatriz.BipFinal);
            Clicar(presenter, ElementoDaMatriz.Cadeado);
            Clicar(presenter, ElementoDaMatriz.Dia);
            Clicar(presenter, ElementoDaMatriz.Menu);

            Assert.Equal(gravacoes, _cenario.Repository.QuantidadeDeGravacoes);
            Assert.Empty(_view.Resultados);
            Assert.Null(_view.Menu);
        }

        [Fact]
        public void DesligarOModoTravaAGradeEFechaOMenu()
        {
            Criar(false);

            _modoEdicao.Ligar();
            Assert.True(_view.Editavel);
            Assert.Equal(0, _view.MenusFechados);

            _modoEdicao.Desligar();
            Assert.False(_view.Editavel);
            Assert.Equal(1, _view.MenusFechados);
        }

        [Fact]
        public void CadaCheckBoxDesligaSoOQueDizEPelaMetadeLigaOsDois()
        {
            TelaDeGradePresenter presenter = Criar();

            Clicar(presenter, ElementoDaMatriz.BipFinal);
            Assert.False(Efetiva().FinalLigado);
            Assert.True(Efetiva().PreFinalLigado);

            presenter.Atualizar();
            Clicar(presenter, ElementoDaMatriz.TodosOsBips);
            Assert.True(Efetiva().FinalLigado);

            presenter.Atualizar();
            Clicar(presenter, ElementoDaMatriz.BipPreFinal);
            Assert.True(Efetiva().FinalLigado);
            Assert.False(Efetiva().PreFinalLigado);
        }

        [Fact]
        public void CadaCliqueLimpaOResultadoAnterior()
        {
            Clicar(Criar(), ElementoDaMatriz.BipFinal);

            Assert.Equal(string.Empty, Assert.Single(_view.Resultados));
        }

        [Fact]
        public void CadeadoContaOQueFezAoFecharEAoAbrir()
        {
            TelaDeGradePresenter presenter = Criar();

            Clicar(presenter, ElementoDaMatriz.Cadeado);
            Assert.Equal(Modelo.Preencher(Textos.CadeadoFechou, "Terça 06:00-07:15"), _view.Resultado);

            presenter.Atualizar();
            Clicar(presenter, ElementoDaMatriz.Cadeado);
            Assert.Equal(Modelo.Preencher(Textos.CadeadoAbertoDesfez, "Terça 06:00-07:15"), _view.Resultado);
        }

        [Fact]
        public void BlocoDesativaEReativaContandoOsCadeados()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Terca, true);
            TelaDeGradePresenter presenter = Criar();

            Clicar(presenter, ElementoDaMatriz.Manha);
            Assert.False(_cenario.Efetiva(_cenario.Segundo, Terca).FinalLigado);
            Assert.EndsWith(Textos.AtencaoUmTravado, _view.Resultado);

            presenter.Atualizar();
            Clicar(presenter, ElementoDaMatriz.Manha);
            Assert.True(_cenario.Efetiva(_cenario.Segundo, Terca).FinalLigado);
        }

        [Fact]
        public void BlocoSemHorarioETodoTravadoExplicam()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Terca, true);
            _cenario.Grade.DefinirCadeado(_cenario.Segundo, Terca, true);
            TelaDeGradePresenter presenter = Criar();

            Clicar(presenter, ElementoDaMatriz.Tarde);
            Assert.Contains("não há horário", _view.Resultado);

            Clicar(presenter, ElementoDaMatriz.Dia);
            Assert.Contains("nada mudou", _view.Resultado);
        }

        [Fact]
        public void ReativarAvisaDosBipsDesligadosNoProprioHorario()
        {
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Terca, new AlteracaoDeBip(false, false, null, true));
            TelaDeGradePresenter presenter = Criar();

            Clicar(presenter, ElementoDaMatriz.Dia);
            presenter.Atualizar();
            Clicar(presenter, ElementoDaMatriz.Dia);

            Assert.Equal(
                Modelo.Preencher(Textos.BlocoReativadoComUmDesligado, Modelo.Preencher(Textos.BlocoDiaInteiro, "Terça")),
                _view.Resultado);
        }

        [Fact]
        public void ReativarContaNoPluralOsHorariosQueSeguemDesligados()
        {
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Terca, new AlteracaoDeBip(false, false, null, true));
            _cenario.Grade.AplicarBip(_cenario.Segundo, Terca, new AlteracaoDeBip(false, false, null, true));
            TelaDeGradePresenter presenter = Criar();

            Clicar(presenter, ElementoDaMatriz.Manha);
            presenter.Atualizar();
            Clicar(presenter, ElementoDaMatriz.Manha);

            string bloco = Modelo.Preencher(Textos.BlocoManha, "Terça");
            Assert.Equal(Modelo.Preencher(Textos.BlocoReativadoComDesligados, bloco, 2), _view.Resultado);
        }

        [Fact]
        public void BlocoContaNoPluralOsCadeados()
        {
            _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("08:30"), CenarioDeGrade.Hora("09:45"));
            _cenario.ReplicarFaltantes();
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Terca, true);
            _cenario.Grade.DefinirCadeado(_cenario.Segundo, Terca, true);

            Clicar(Criar(), ElementoDaMatriz.Dia);

            string bloco = Modelo.Preencher(Textos.BlocoDiaInteiro, "Terça");
            Assert.Equal(
                Modelo.Preencher(Textos.BlocoDesativado, bloco) + " " + Modelo.Preencher(Textos.AtencaoTravados, 2),
                _view.Resultado);
        }

        [Fact]
        public void FalhaAoGravarMostraOMotivoERemostraAGrade()
        {
            TelaDeGradePresenter presenter = Criar();
            _cenario.Repository.FalhaAoSalvar = new IOException("em uso");

            Clicar(presenter, ElementoDaMatriz.TodosOsBips);

            Assert.Contains("em uso", Assert.Single(_mensageiro.Mensagens));
            Assert.Equal(2, _view.GradesMostradas);
        }

        [Fact]
        public void MenuSoOfereceVoltarAoMoldeNoDiaQueDifere()
        {
            MudarTerca();
            TelaDeGradePresenter presenter = Criar();

            Clicar(presenter, ElementoDaMatriz.Menu, DiaDaSemana.Segunda);
            Assert.False(_view.Menu.PodeVoltarAoMolde);

            Clicar(presenter, ElementoDaMatriz.Menu);
            Assert.True(_view.Menu.PodeVoltarAoMolde);
            Assert.Equal("Terça, 06:00-07:00", _view.Menu.Titulo);

            _view.Menu.VoltarAoMolde();
            Assert.False(Estado().DifereDoMolde);
            Assert.Equal(
                Modelo.Preencher(Textos.DiaVoltouAoMolde, "Terça", "06:00-07:15"), _view.Resultado);
        }

        [Fact]
        public void ItemDoMenuNaoAgeSeOModoFoiDesligado()
        {
            TelaDeGradePresenter presenter = Criar();
            Clicar(presenter, ElementoDaMatriz.Menu);
            _modoEdicao.Desligar();

            _view.Menu.MudarPeriodo();
            _view.Menu.ConfigurarBips();

            Assert.Empty(_view.Dialogos);
        }

        [Fact]
        public void HorarioDoDiaComCadeadoAvisaSemAbrirODialogo()
        {
            TelaDeGradePresenter presenter = Criar();
            Clicar(presenter, ElementoDaMatriz.Menu);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Terca, true);

            _view.Menu.MudarPeriodo();

            Assert.Contains("Abra o cadeado antes", Assert.Single(_mensageiro.Mensagens));
            Assert.Empty(_view.Dialogos);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DialogoDoHorarioDoDiaSoAnunciaSeGravou(bool grava)
        {
            TelaDeGradePresenter presenter = Criar();
            _view.DialogoDeHorarioGrava = grava;
            if (grava)
            {
                _view.AoAbrirODialogoDeHorario = MudarTerca;
            }

            Clicar(presenter, ElementoDaMatriz.Menu);
            _view.Menu.MudarPeriodo();

            Assert.Equal("horario 06:00-07:15 Terca", Assert.Single(_view.Dialogos));
            Assert.Equal(
                grava ? Modelo.Preencher(Textos.HorarioDoDiaAlterado, "Terça") : string.Empty, _view.Resultado);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("só nesta célula")]
        public void DialogoDoBipSoAnunciaSeGravou(string ondeGravou)
        {
            TelaDeGradePresenter presenter = Criar();
            _view.OndeODialogoDoBipGrava = ondeGravou;

            Clicar(presenter, ElementoDaMatriz.Menu);
            _view.Menu.ConfigurarBips();

            Assert.Equal("bip " + _cenario.Primeiro + " Terca", Assert.Single(_view.Dialogos));
            Assert.Equal(
                ondeGravou == null ? string.Empty : Modelo.Preencher(Textos.BipsGravados, ondeGravou),
                _view.Resultado);
        }

        private static void Clicar(
            TelaDeGradePresenter presenter, ElementoDaMatriz elemento, DiaDaSemana dia = Terca)
        {
            presenter.Acionar(new AlvoDaMatriz(elemento, 0, dia));
        }

        private TelaDeGradePresenter Criar(bool editando = true)
        {
            TelaDeGradePresenter presenter = new TelaDeGradePresenter(
                _view, _cenario.Grade, _cenario.Configuracao, _cenario.Relogio, _mensageiro, _modoEdicao);
            if (editando)
            {
                _modoEdicao.Ligar();
            }

            presenter.Atualizar();
            return presenter;
        }

        private void MudarTerca()
        {
            _cenario.Grade.AlterarHorarioNoDia(
                _cenario.Primeiro, Terca, CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("07:00"));
        }

        private EstadoDaCelula Estado()
        {
            return _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Terca);
        }

        private ConfiguracaoBip Efetiva()
        {
            return _cenario.Efetiva(_cenario.Primeiro, Terca);
        }
    }
}
