using System;
using System.IO;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class MinutagemPresenterTests
    {
        private readonly CenarioDaConfiguracaoGlobal _cenario = new CenarioDaConfiguracaoGlobal();

        private MinutagemPresenter Presenter
        {
            get { return _cenario.Presenter.Minutagem; }
        }

        [Fact]
        public void LigarEDesligarGravaNaHoraEMexeSoNaqueleBip()
        {
            Presenter.LigarPreFinal(false);
            Assert.False(_cenario.Padrao.PreFinalLigado);
            Assert.True(_cenario.Padrao.FinalLigado);

            Presenter.LigarFinal(false);
            Presenter.LigarPreFinal(true);
            Assert.True(_cenario.Padrao.PreFinalLigado);
            Assert.False(_cenario.Padrao.FinalLigado);
            Assert.Equal(ConfiguracaoBip.MinutosPreFinalPadrao, _cenario.Padrao.MinutosPreFinal);
            Assert.Equal(ConfiguracaoBip.SomFinalPadrao, _cenario.Padrao.SomFinal);
        }

        [Fact]
        public void OsMinutosEsperamOUsuarioPararDeDigitar()
        {
            int gravacoes = _cenario.Gravacoes;
            _cenario.View.Digitar(1);
            _cenario.View.Digitar(17);
            Assert.True(_cenario.DosMinutos.Contando);
            Assert.Equal(gravacoes, _cenario.Gravacoes);

            _cenario.DosMinutos.Vencer();
            Assert.False(_cenario.DosMinutos.Contando);
            Assert.Equal(gravacoes + 1, _cenario.Gravacoes);
            Assert.Equal(17, _cenario.Padrao.MinutosPreFinal);
        }

        [Fact]
        public void DigitarOMesmoNumeroNaoGrava()
        {
            int gravacoes = _cenario.Gravacoes;
            _cenario.View.Digitar(ConfiguracaoBip.MinutosPreFinalPadrao);
            _cenario.DosMinutos.Vencer();

            Assert.Equal(gravacoes, _cenario.Gravacoes);
        }

        [Fact]
        public void OutraMudancaNaoDesfazOsMinutosAindaNaoGravados()
        {
            _cenario.View.Digitar(17);
            Presenter.LigarFinal(false);
            _cenario.Presenter.Atualizar();

            Assert.Equal(17, _cenario.View.MinutosDigitados);
            Assert.False(_cenario.View.FinalLigado);
        }

        /// <summary>Mostrar o valor gravado tambem dispara o aviso do campo; sem a trava, agendaria outra gravacao.</summary>
        [Fact]
        public void MostrarOsMinutosGravadosNaoAgendaGravacao()
        {
            _cenario.Interface.Base.Configuracao.Alterar(
                atual => atual.ComPadraoGlobal(new ConfiguracaoBip(minutosPreFinal: 25)));
            _cenario.Presenter.Atualizar();

            Assert.Equal(25, _cenario.View.MinutosDigitados);
            Assert.False(_cenario.DosMinutos.Contando);
        }

        [Fact]
        public void SemOModoEdicaoTudoVoltaAoQueEstaGravado()
        {
            _cenario.Interface.ModoEdicao.Desligar();
            int gravacoes = _cenario.Gravacoes;
            int atualizacoes = _cenario.View.Atualizacoes;
            _cenario.View.Digitar(17);
            Presenter.LigarPreFinal(false);
            Presenter.LigarFinal(false);

            Assert.Equal(ConfiguracaoBip.MinutosPreFinalPadrao, _cenario.View.MinutosDigitados);
            Assert.False(_cenario.DosMinutos.Contando);
            Assert.Equal(atualizacoes + 3, _cenario.View.Atualizacoes);
            Assert.Equal(gravacoes, _cenario.Gravacoes);
        }

        [Fact]
        public void FalhaAoGravarMostraOMotivoEVoltaAoAnterior()
        {
            _cenario.Interface.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            Presenter.LigarPreFinal(false);

            Assert.Single(_cenario.Interface.Mensageiro.Mensagens);
            Assert.True(_cenario.View.PreFinalLigado);
        }

        [Fact]
        public void ContaQuemNaoSegueCadaBip()
        {
            Assert.Empty(_cenario.View.ForaDoPreFinal);
            Assert.Empty(_cenario.View.ForaDoFinal);

            _cenario.Interface.Base.Configuracao.Alterar(atual => atual.ComGrade(new GradeSemanal(
                new[]
                {
                    new Horario(1, CriarHora(6), CriarHora(7)).ComBips(null, null, 15),
                    new Horario(2, CriarHora(7), CriarHora(8)).ComBips(false, true, null)
                },
                Array.Empty<CelulaGrade>())));
            _cenario.Presenter.Atualizar();
            Assert.StartsWith("2 de 2 horários têm", _cenario.View.ForaDoPreFinal);
            Assert.StartsWith("1 de 2 horários têm", _cenario.View.ForaDoFinal);

            _cenario.Interface.Base.Configuracao.Alterar(atual => atual.ComGrade(new GradeSemanal(
                new[] { new Horario(1, CriarHora(6), CriarHora(7)).ComBips(false, null, null) },
                Array.Empty<CelulaGrade>())));
            _cenario.Presenter.Atualizar();
            Assert.Empty(_cenario.View.ForaDoPreFinal);
            Assert.StartsWith("1 de 1 horário tem", _cenario.View.ForaDoFinal);
        }

        private static TimeSpan CriarHora(int hora)
        {
            return TimeSpan.FromHours(hora);
        }
    }
}
