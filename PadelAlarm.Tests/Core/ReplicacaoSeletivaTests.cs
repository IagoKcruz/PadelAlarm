using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    /// <summary>"Configurar para os dias da semana": so os marcados voltam ao molde, e nunca uma travada.</summary>
    public class ReplicacaoSeletivaTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        private GradeSemanal Atual
        {
            get { return _cenario.Configuracao.Atual.Grade; }
        }

        [Fact]
        public void ReplicarUmDe14NaoMudaOsOutros13()
        {
            for (int indice = 2; indice < 14; indice++)
            {
                TimeSpan inicio = Hora("06:00") + TimeSpan.FromMinutes(75 * indice);
                TimeSpan fim = inicio + TimeSpan.FromMinutes(75);
                _cenario.Grade.AdicionarHorario(inicio, fim < TimeSpan.FromDays(1) ? fim : fim - TimeSpan.FromDays(1));
            }

            _cenario.ReplicarFaltantes();
            foreach (Horario horario in Atual.Horarios)
            {
                Ajustar(horario.Id, DiaDaSemana.Quarta);
                Ajustar(horario.Id, DiaDaSemana.Quinta);
                _cenario.Grade.DefinirCadeado(horario.Id, DiaDaSemana.Quinta, true);
            }

            GradeSemanal antes = Atual;
            _cenario.Grade.ReplicarParaSemana(new[] { _cenario.Segundo });

            Assert.Equal(14, Atual.Horarios.Count);
            Assert.Equal(antes.Horarios, Atual.Horarios);
            Assert.All(
                antes.Celulas.Where(celula => celula.HorarioId != _cenario.Segundo),
                celula =>
                {
                    Assert.Same(celula, Atual.ObterCelula(celula.HorarioId, celula.Dia));
                    Assert.Same(
                        antes.ObterExcecao(celula.HorarioId, celula.Dia), Atual.ObterExcecao(celula.HorarioId, celula.Dia));
                });
            Assert.False(_cenario.Grade.ObterEstadoDaCelula(_cenario.Segundo, DiaDaSemana.Quarta).DifereDoMolde);
        }

        [Fact]
        public void MarcadoVoltaAoMoldeMenosNaTravada()
        {
            foreach (DiaDaSemana dia in new[] { DiaDaSemana.Terca, DiaDaSemana.Quarta })
            {
                Ajustar(_cenario.Primeiro, dia);
                _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, dia, Hora("10:00"), Hora("11:15"));
            }

            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Quarta, true);
            CelulaGrade travada = Atual.ObterCelula(_cenario.Primeiro, DiaDaSemana.Quarta);
            ExcecaoDeHorario excecao = Atual.ObterExcecao(_cenario.Primeiro, DiaDaSemana.Quarta);

            AlcanceDaReplicacao previsto = _cenario.Grade.PreverReplicacao(new[] { _cenario.Primeiro });
            ResultadoDoLote feito = _cenario.Grade.ReplicarParaSemana(new[] { _cenario.Primeiro });

            Assert.True(previsto.ApagaAjustes);
            Assert.Equal(new[] { 1, 6 }, new[] { previsto.Horarios, previsto.Dias });
            Assert.Equal(new[] { 6, 1 }, new[] { feito.Alteradas, feito.Travadas });
            Assert.Equal(new[] { 6, 1 }, new[] { previsto.Celulas.Alteradas, previsto.Celulas.Travadas });
            EstadoDaCelula terca = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Terca);
            Assert.False(terca.DifereDoMolde || terca.PossuiAlteracao);
            Assert.Equal("06:00-07:15", terca.Horario.ToString());
            Assert.True(terca.Configuracao.FinalLigado);
            Assert.Equal(10, terca.Configuracao.MinutosPreFinal);
            Assert.Same(travada, Atual.ObterCelula(_cenario.Primeiro, DiaDaSemana.Quarta));
            Assert.Same(excecao, Atual.ObterExcecao(_cenario.Primeiro, DiaDaSemana.Quarta));
        }

        [Fact]
        public void PreverNaoGravaEZeroMarcadosNaoFazNada()
        {
            Ajustar(_cenario.Primeiro, DiaDaSemana.Terca);
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            _cenario.Grade.PreverReplicacao(new[] { _cenario.Primeiro });
            ResultadoDoLote resultado = _cenario.Grade.ReplicarParaSemana(Array.Empty<int>());

            Assert.Equal(0, resultado.Alteradas + resultado.Travadas);
            Assert.False(resultado.TudoTravado);
            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        [Fact]
        public void DiaSoContaSeAlgumMarcadoMudarNele()
        {
            Travar(_cenario.Primeiro, DiaDaSemana.Segunda);
            Travar(_cenario.Segundo, DiaDaSemana.Segunda);
            Travar(_cenario.Segundo, DiaDaSemana.Terca);

            AlcanceDaReplicacao alcance =
                _cenario.Grade.PreverReplicacao(new[] { _cenario.Primeiro, _cenario.Segundo });

            Assert.Equal(new[] { 2, 6, 3 }, new[] { alcance.Horarios, alcance.Dias, alcance.Celulas.Travadas });
            Assert.False(alcance.ApagaAjustes);
        }

        [Fact]
        public void ComTudoTravadoNadaEGravado()
        {
            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                Travar(_cenario.Primeiro, dia);
            }

            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            Assert.True(_cenario.Grade.ReplicarParaSemana(new[] { _cenario.Primeiro }).TudoTravado);
            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        /// <summary>A travada segura um lugar que o molde do marcado quer de volta naquele dia.</summary>
        [Fact]
        public void ConflitoComTravadaRecusaTudoDizendoODiaSemGravar()
        {
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, DiaDaSemana.Terca, Hora("10:00"), Hora("11:15"));
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Segundo, DiaDaSemana.Terca, Hora("06:30"), Hora("07:45"));
            Travar(_cenario.Segundo, DiaDaSemana.Terca);
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            foreach (int[] marcados in new[] { new[] { _cenario.Primeiro }, new[] { _cenario.Primeiro, _cenario.Segundo } })
            {
                HorarioSobrepostoException recusa = Assert.Throws<HorarioSobrepostoException>(
                    () => _cenario.Grade.ReplicarParaSemana(marcados));
                Assert.Throws<HorarioSobrepostoException>(() => _cenario.Grade.PreverReplicacao(marcados));
                Assert.Equal(DiaDaSemana.Terca, recusa.Detalhe.Dia);
            }

            HorarioSobrepostoException soOPrimeiro = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.ReplicarParaSemana(new[] { _cenario.Primeiro }));
            Assert.Equal(_cenario.Primeiro, soOPrimeiro.Horario.Id);
            Assert.Equal("06:30-07:45", soOPrimeiro.Conflito.ToString());
            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        [Fact]
        public void TrocaDeLugarEntreDoisSoVoltaSeOsDoisForemMarcados()
        {
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, DiaDaSemana.Terca, Hora("10:00"), Hora("11:15"));
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Segundo, DiaDaSemana.Terca, Hora("06:00"), Hora("07:15"));

            Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.ReplicarParaSemana(new[] { _cenario.Primeiro }));
            _cenario.Grade.ReplicarParaSemana(new[] { _cenario.Primeiro, _cenario.Segundo });

            Assert.Empty(Atual.Excecoes);
        }

        [Fact]
        public void MadrugadaDaVesperaTravadaTambemConta()
        {
            int noturno = _cenario.Grade.AdicionarHorario(Hora("22:00"), Hora("23:15")).Id;
            _cenario.ReplicarFaltantes();
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, DiaDaSemana.Segunda, Hora("10:00"), Hora("11:15"));
            _cenario.Grade.AlterarHorarioNoDia(noturno, DiaDaSemana.Domingo, Hora("23:00"), Hora("06:30"));
            Travar(noturno, DiaDaSemana.Domingo);

            ConflitoDeHorario conflito = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.ReplicarParaSemana(new[] { _cenario.Primeiro })).Detalhe;

            Assert.Equal(_cenario.Primeiro, conflito.Horario.Id);
            Assert.Equal(DiaDaSemana.Segunda, conflito.Dia);
            Assert.Equal(DiaDaSemana.Domingo, conflito.DiaDoConflito);
        }

        [Fact]
        public void HorarioInexistenteERecusado()
        {
            Assert.Throws<KeyNotFoundException>(() => _cenario.Grade.ReplicarParaSemana(new[] { 99 }));
        }

        private static TimeSpan Hora(string texto)
        {
            return CenarioDeGrade.Hora(texto);
        }

        private void Travar(int horarioId, DiaDaSemana dia)
        {
            _cenario.Grade.DefinirCadeado(horarioId, dia, true);
        }

        private void Ajustar(int horarioId, DiaDaSemana dia)
        {
            _cenario.Grade.AplicarBip(horarioId, dia, new AlteracaoDeBip(false, false, 20));
        }
    }
}
