using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Storage;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>
    /// As 32 combinacoes de permissao, config.json e copia de seguranca. A tabela e a especificacao: um caso sem linha,
    /// ou com duas, falha.
    /// </summary>
    public sealed class EstadosDaPastaDeDadosTests : IDisposable
    {
        private const bool Sim = true;
        private const bool Nao = false;

        private static readonly Regra[] Tabela =
        {
            // programa grava, alternativa grava, grade no programa, grade na alternativa, .bak na alternativa
            new Regra(Pasta.Programa, null, Sim, Tanto, Tanto, Nao, Tanto),
            new Regra(Pasta.Programa, "há outra em", Sim, Tanto, Tanto, Sim, Tanto),
            new Regra(Pasta.Alternativa, null, Nao, Sim, Tanto, Sim, Tanto),
            new Regra(Pasta.Alternativa, null, Nao, Sim, Tanto, Nao, Nao),
            new Regra(Pasta.Alternativa, "config.json.bak", Nao, Sim, Tanto, Nao, Sim),
            new Regra(Pasta.Alternativa, "Nenhuma alteração", Nao, Nao, Tanto, Sim, Tanto),
            new Regra(Pasta.Programa, "Nenhuma alteração", Nao, Nao, Tanto, Nao, Tanto)
        };

        private readonly PastaTemporaria _raiz = new PastaTemporaria();
        private readonly CaminhosDoApp _programa;
        private readonly CaminhosDoApp _alternativa;

        public EstadosDaPastaDeDadosTests()
        {
            _programa = new CaminhosDoApp(Path.Combine(_raiz.Caminho, "programa"));
            _alternativa = new CaminhosDoApp(Path.Combine(_raiz.Caminho, "alternativa"));
            Directory.CreateDirectory(_programa.PastaBase);
            Directory.CreateDirectory(_alternativa.PastaBase);
        }

        private enum Pasta
        {
            Programa,
            Alternativa
        }

        /// <summary>A condicao nao importa naquela linha da tabela.</summary>
        private static bool? Tanto
        {
            get { return null; }
        }

        public static IEnumerable<object[]> Combinacoes()
        {
            bool[] opcoes = { Sim, Nao };
            return from programaGrava in opcoes
                   from alternativaGrava in opcoes
                   from gradeNoPrograma in opcoes
                   from gradeNaAlternativa in opcoes
                   from copiaNaAlternativa in opcoes
                   select new object[]
                   {
                       programaGrava, alternativaGrava, gradeNoPrograma, gradeNaAlternativa, copiaNaAlternativa
                   };
        }

        public void Dispose()
        {
            PermissaoDeTeste.PermitirGravacao(_programa.PastaBase);
            PermissaoDeTeste.PermitirGravacao(_alternativa.PastaBase);
            _raiz.Dispose();
        }

        [Theory]
        [MemberData(nameof(Combinacoes))]
        public void SegueATabela(
            bool programaGrava,
            bool alternativaGrava,
            bool gradeNoPrograma,
            bool gradeNaAlternativa,
            bool copiaNaAlternativa)
        {
            Regra regra = Tabela.Single(item => item.Vale(
                programaGrava, alternativaGrava, gradeNoPrograma, gradeNaAlternativa, copiaNaAlternativa));
            CriarSe(gradeNoPrograma, _programa.ArquivoDeConfiguracao, "do programa");
            CriarSe(gradeNaAlternativa, _alternativa.ArquivoDeConfiguracao, "da alternativa");
            CriarSe(copiaNaAlternativa, _alternativa.ArquivoDeConfiguracao + ".bak", "copia");
            NegarSe(!programaGrava, _programa.PastaBase);
            NegarSe(!alternativaGrava, _alternativa.PastaBase);

            CaminhosDoApp caminhos =
                PastaDeDados.Localizar(_programa.PastaBase, _alternativa.PastaBase).Preparar(pasta => { });

            Assert.Equal((regra.Resultado == Pasta.Programa ? _programa : _alternativa).PastaBase, caminhos.PastaBase);
            Assert.Equal(regra.Aviso == null ? 0 : 1, caminhos.Avisos.Count);
            Assert.All(caminhos.Avisos, aviso => Assert.Contains(regra.Aviso, aviso));

            // Nenhuma grade que existia muda; a do programa so e a semente de uma alternativa nunca usada.
            bool semente = !programaGrava && alternativaGrava && gradeNoPrograma && !copiaNaAlternativa;
            string semGradePropria = semente ? "do programa" : null;
            Assert.Equal(gradeNoPrograma ? "do programa" : null, LerGrade(_programa));
            Assert.Equal(gradeNaAlternativa ? "da alternativa" : semGradePropria, LerGrade(_alternativa));
        }

        /// <summary>
        /// Refina a linha "alternativa grava, com grade" da tabela, em que a da alternativa e sempre a gravada por ultimo.
        /// </summary>
        [Theory]
        [InlineData(1, "do programa", "da alternativa", true)]
        [InlineData(1, "igual", "igual", false)]
        [InlineData(0, "do programa", "da alternativa", false)]
        [InlineData(-1, "do programa", "da alternativa", false)]
        public void GradeDoProgramaMaisNovaQueAEmUsoGeraAviso(
            int diasAMais,
            string noPrograma,
            string naAlternativa,
            bool avisa)
        {
            DateTime data = new DateTime(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc);
            File.WriteAllText(_programa.ArquivoDeConfiguracao, noPrograma);
            File.WriteAllText(_alternativa.ArquivoDeConfiguracao, naAlternativa);
            File.SetLastWriteTimeUtc(_programa.ArquivoDeConfiguracao, data.AddDays(diasAMais));
            File.SetLastWriteTimeUtc(_alternativa.ArquivoDeConfiguracao, data);
            PermissaoDeTeste.NegarGravacao(_programa.PastaBase);

            CaminhosDoApp caminhos =
                PastaDeDados.Localizar(_programa.PastaBase, _alternativa.PastaBase).Preparar(pasta => { });

            Assert.Equal(_alternativa.PastaBase, caminhos.PastaBase);
            Assert.Equal(avisa ? 1 : 0, caminhos.Avisos.Count);
            Assert.All(caminhos.Avisos, aviso => Assert.Contains("é mais nova", aviso));
            Assert.Equal(noPrograma, LerGrade(_programa));
            Assert.Equal(naAlternativa, LerGrade(_alternativa));
        }

        private static string LerGrade(CaminhosDoApp caminhos)
        {
            return File.Exists(caminhos.ArquivoDeConfiguracao) ? File.ReadAllText(caminhos.ArquivoDeConfiguracao) : null;
        }

        private static void CriarSe(bool condicao, string arquivo, string conteudo)
        {
            if (condicao)
            {
                File.WriteAllText(arquivo, conteudo);
            }
        }

        private static void NegarSe(bool condicao, string pasta)
        {
            if (condicao)
            {
                PermissaoDeTeste.NegarGravacao(pasta);
            }
        }

        private sealed class Regra
        {
            private readonly bool?[] _condicoes;

            public Regra(Pasta resultado, string aviso, params bool?[] condicoes)
            {
                Resultado = resultado;
                Aviso = aviso;
                _condicoes = condicoes;
            }

            public Pasta Resultado { get; }

            public string Aviso { get; }

            public bool Vale(params bool[] caso)
            {
                return _condicoes.Zip(caso, (condicao, valor) => condicao == null || condicao == valor).All(vale => vale);
            }
        }
    }
}
