using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class AreaAlteradaTests
    {
        private static readonly Horario Molde = new Horario(1, TimeSpan.FromHours(6), TimeSpan.FromHours(7));
        private static readonly ExcecaoDeHorario SoMinutos =
            new ExcecaoDeHorario(1, DiaDaSemana.Terca, minutosPreFinal: 10);

        private readonly GeometriaDaMatriz _geometria = new GeometriaDaMatriz(15, 1300, 0);

        /// <summary>Cada item muda uma coisa so. Campo novo desenhado na celula entra aqui e em AreaAlterada.</summary>
        public static TheoryData<string> Mudancas
        {
            get
            {
                TheoryData<string> dados = new TheoryData<string>();
                foreach (string nome in CriarMudancas().Keys)
                {
                    dados.Add(nome);
                }

                return dados;
            }
        }

        [Theory]
        [MemberData(nameof(Mudancas))]
        public void CadaCoisaDesenhadaNaCelulaRepintaSoEla(string mudanca)
        {
            KeyValuePair<EstadoDaCelula, EstadoDaCelula> par = CriarMudancas()[mudanca];
            Rectangle celula = _geometria.ObterCelula(0, DiaDaSemana.Terca);

            Assert.Equal(celula, Obter(par.Key, par.Value));
            Assert.Equal(celula, Obter(par.Value, par.Key));
            Assert.Equal(Rectangle.Empty, Obter(par.Key, par.Key));
        }

        [Fact]
        public void EstadoIgualEmObjetoNovoNaoRepinta()
        {
            Assert.Equal(Rectangle.Empty, Obter(Criar(), Criar()));
            Assert.Equal(Rectangle.Empty, Obter(null, null));
        }

        [Fact]
        public void LinhaCobertaPeloCabecalhoNaoRepinta()
        {
            GeometriaDaMatriz rolada = new GeometriaDaMatriz(15, 1300, 66);
            Assert.Equal(
                Rectangle.Empty,
                AreaAlterada.Obter(new[] { Linha(Criar()) }, new[] { Linha(Criar(fechado: true)) }, rolada, 600));
        }

        [Fact]
        public void LinhaQueMudaDeLugarOuDeAlturaPedeTudo()
        {
            LinhaDaMatriz comum = Linha(Criar());
            LinhaDaMatriz comFaixa = Linha(Criar(excecao: SoMinutos));

            Assert.True(AreaAlterada.TemAsMesmasLinhas(new[] { comum }, new[] { Linha(Criar(fechado: true)) }));
            Assert.False(AreaAlterada.TemAsMesmasLinhas(new[] { comum }, new[] { comFaixa }));
            Assert.False(AreaAlterada.TemAsMesmasLinhas(new[] { comum }, new[] { comum, comum }));
            Assert.False(AreaAlterada.TemAsMesmasLinhas(
                new[] { comum }, new[] { new LinhaDaMatriz(new Horario(2, Molde.Inicio, Molde.Fim), comum.Estados) }));
        }

        private static Dictionary<string, KeyValuePair<EstadoDaCelula, EstadoDaCelula>> CriarMudancas()
        {
            ExcecaoDeHorario periodo = new ExcecaoDeHorario(1, DiaDaSemana.Terca, Molde.Inicio, Molde.Fim);
            ExcecaoDeHorario periodoEMinutos = new ExcecaoDeHorario(1, DiaDaSemana.Terca, Molde.Inicio, Molde.Fim, 10);
            return new Dictionary<string, KeyValuePair<EstadoDaCelula, EstadoDaCelula>>
            {
                ["cadeado"] = Par(Criar(), Criar(fechado: true)),
                ["alteracao temporaria"] = Par(Criar(), Criar(alterada: true)),
                ["bip final"] = Par(Criar(), Criar(configuracao: new ConfiguracaoBip(finalLigado: false))),
                ["bip pre-final"] = Par(Criar(), Criar(configuracao: new ConfiguracaoBip(preFinalLigado: false))),
                ["minutos"] = Par(Criar(), Criar(configuracao: new ConfiguracaoBip(minutosPreFinal: 11))),
                ["inicio"] = Par(Criar(), Criar(horario: new Horario(1, TimeSpan.FromHours(5), Molde.Fim))),
                ["fim"] = Par(Criar(), Criar(horario: new Horario(1, Molde.Inicio, TimeSpan.FromHours(8)))),
                ["excecao"] = Par(Criar(), Criar(excecao: SoMinutos)),
                ["excecao ganha periodo"] = Par(Criar(excecao: SoMinutos), Criar(excecao: periodoEMinutos)),
                ["excecao ganha minutos"] = Par(Criar(excecao: periodo), Criar(excecao: periodoEMinutos)),
                ["deixa de tocar"] = Par(Criar(), null)
            };
        }

        private static KeyValuePair<EstadoDaCelula, EstadoDaCelula> Par(EstadoDaCelula antes, EstadoDaCelula depois)
        {
            return new KeyValuePair<EstadoDaCelula, EstadoDaCelula>(antes, depois);
        }

        private static EstadoDaCelula Criar(
            Horario horario = null,
            ConfiguracaoBip configuracao = null,
            bool fechado = false,
            bool alterada = false,
            ExcecaoDeHorario excecao = null)
        {
            return new EstadoDaCelula(
                horario ?? new Horario(1, Molde.Inicio, Molde.Fim),
                configuracao ?? new ConfiguracaoBip(),
                fechado,
                alterada,
                excecao);
        }

        /// <summary>A celula e a de terca; os outros dias nunca mudam.</summary>
        private static LinhaDaMatriz Linha(EstadoDaCelula terca)
        {
            return new LinhaDaMatriz(
                Molde, Calendario.DiasDaSemana.ToDictionary(dia => dia, dia => dia == DiaDaSemana.Terca ? terca : Criar()));
        }

        private Rectangle Obter(EstadoDaCelula antes, EstadoDaCelula depois)
        {
            return AreaAlterada.Obter(new[] { Linha(antes) }, new[] { Linha(depois) }, _geometria, 600);
        }
    }
}
