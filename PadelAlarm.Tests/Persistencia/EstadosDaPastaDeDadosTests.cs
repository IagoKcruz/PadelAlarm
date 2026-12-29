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
    /// As 48 combinacoes de permissao, config.json e origem.txt. A tabela e a especificacao: um caso sem linha, ou com
    /// duas, falha.
    /// </summary>
    public sealed class EstadosDaPastaDeDadosTests : IDisposable
    {
        private const bool Sim = true;
        private const bool Nao = false;

        private static readonly Regra[] Tabela =
        {
            // origem, programa grava, alternativa grava, grade no programa, grade na alternativa => pasta e avisos
            new Regra(Origem.Ausente, Sim, Tanto, Tanto, Tanto, Pasta.Programa),
            new Regra(Origem.Ausente, Nao, Sim, Tanto, Nao, Pasta.Alternativa),
            new Regra(Origem.Ausente, Nao, Sim, Nao, Sim, Pasta.Alternativa),
            new Regra(Origem.Ausente, Nao, Sim, Sim, Sim, Pasta.Alternativa, "já tinha outra grade"),
            new Regra(Origem.Ausente, Nao, Nao, Tanto, Nao, Pasta.Programa, "nem levar os dados"),
            new Regra(Origem.Ausente, Nao, Nao, Nao, Sim, Pasta.Alternativa, "gravação nessa pasta"),
            new Regra(
                Origem.Ausente, Nao, Nao, Sim, Sim, Pasta.Alternativa, "já tinha outra grade", "gravação nessa pasta"),
            new Regra(Origem.Lista, Tanto, Sim, Tanto, Sim, Pasta.Alternativa),
            new Regra(Origem.Lista, Tanto, Sim, Sim, Nao, Pasta.Alternativa, "levou para lá"),
            new Regra(Origem.Lista, Tanto, Sim, Nao, Nao, Pasta.Alternativa),
            new Regra(Origem.Lista, Tanto, Nao, Tanto, Sim, Pasta.Alternativa, "gravação nessa pasta"),
            new Regra(Origem.Lista, Tanto, Nao, Sim, Nao, Pasta.Programa, "nem conseguiu levar"),
            new Regra(Origem.Lista, Sim, Nao, Nao, Nao, Pasta.Programa),
            new Regra(Origem.Lista, Nao, Nao, Nao, Nao, Pasta.Programa, "nem levar os dados"),
            new Regra(Origem.Ilegivel, Tanto, Sim, Tanto, Sim, Pasta.Alternativa, "não conseguiu conferir"),
            new Regra(Origem.Ilegivel, Tanto, Sim, Sim, Nao, Pasta.Alternativa, "levou para lá"),
            new Regra(Origem.Ilegivel, Tanto, Sim, Nao, Nao, Pasta.Alternativa),
            new Regra(
                Origem.Ilegivel, Tanto, Nao, Tanto, Sim, Pasta.Alternativa, "não conseguiu conferir", "gravação nessa pasta"),
            new Regra(Origem.Ilegivel, Tanto, Nao, Sim, Nao, Pasta.Programa, "nem conseguiu levar"),
            new Regra(Origem.Ilegivel, Sim, Nao, Nao, Nao, Pasta.Programa),
            new Regra(Origem.Ilegivel, Nao, Nao, Nao, Nao, Pasta.Programa, "nem levar os dados")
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

        /// <summary>A condicao nao importa naquela linha da tabela.</summary>
        private static bool? Tanto
        {
            get { return null; }
        }

        public enum Origem
        {
            Ausente,
            Lista,
            Ilegivel
        }

        private enum Pasta
        {
            Programa,
            Alternativa
        }

        public static IEnumerable<object[]> Combinacoes()
        {
            bool[] opcoes = { Sim, Nao };
            return from origem in new[] { Origem.Ausente, Origem.Lista, Origem.Ilegivel }
                   from programaGrava in opcoes
                   from alternativaGrava in opcoes
                   from gradeNoPrograma in opcoes
                   from gradeNaAlternativa in opcoes
                   select new object[] { origem, programaGrava, alternativaGrava, gradeNoPrograma, gradeNaAlternativa };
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
            Origem origem,
            bool programaGrava,
            bool alternativaGrava,
            bool gradeNoPrograma,
            bool gradeNaAlternativa)
        {
            Regra regra = Tabela.Single(item => item.Vale(
                origem, programaGrava, alternativaGrava, gradeNoPrograma, gradeNaAlternativa));
            Montar(origem, programaGrava, alternativaGrava, gradeNoPrograma, gradeNaAlternativa);

            CaminhosDoApp caminhos;
            IReadOnlyList<string> registro;
            using (origem == Origem.Ilegivel
                ? File.Open(_alternativa.ArquivoDeOrigem, FileMode.Open, FileAccess.Read, FileShare.None)
                : null)
            {
                caminhos = PastaDeDados.Localizar(_programa.PastaBase, _alternativa.PastaBase)
                    .Preparar(pasta => { }, out registro);
            }

            Assert.Equal((regra.Resultado == Pasta.Programa ? _programa : _alternativa).PastaBase, caminhos.PastaBase);
            Assert.Equal(regra.Avisos.Length, caminhos.Avisos.Count);
            Assert.All(regra.Avisos.Zip(caminhos.Avisos, Tuple.Create), par => Assert.Contains(par.Item1, par.Item2));
            Assert.Equal(caminhos.Avisos, registro.Take(caminhos.Avisos.Count));

            // Nenhuma grade que existia muda; a do programa so preenche a falta da outra.
            bool copia = (origem != Origem.Ausente || !programaGrava) && alternativaGrava && gradeNoPrograma;
            Assert.Equal(gradeNoPrograma ? "do programa" : null, LerGrade(_programa));
            string semGradePropria = copia ? "do programa" : null;
            Assert.Equal(gradeNaAlternativa ? "da alternativa" : semGradePropria, LerGrade(_alternativa));
        }

        private static string LerGrade(CaminhosDoApp caminhos)
        {
            return File.Exists(caminhos.ArquivoDeConfiguracao) ? File.ReadAllText(caminhos.ArquivoDeConfiguracao) : null;
        }

        private void Montar(
            Origem origem,
            bool programaGrava,
            bool alternativaGrava,
            bool gradeNoPrograma,
            bool gradeNaAlternativa)
        {
            if (gradeNoPrograma)
            {
                File.WriteAllText(_programa.ArquivoDeConfiguracao, "do programa");
            }

            if (gradeNaAlternativa)
            {
                File.WriteAllText(_alternativa.ArquivoDeConfiguracao, "da alternativa");
            }

            if (origem != Origem.Ausente)
            {
                File.WriteAllText(_alternativa.ArquivoDeOrigem, _programa.PastaBase);
            }

            if (!programaGrava)
            {
                PermissaoDeTeste.NegarGravacao(_programa.PastaBase);
            }

            if (!alternativaGrava)
            {
                PermissaoDeTeste.NegarGravacao(_alternativa.PastaBase);
            }
        }

        private sealed class Regra
        {
            private readonly Origem _origem;
            private readonly bool?[] _condicoes;

            public Regra(
                Origem origem,
                bool? programaGrava,
                bool? alternativaGrava,
                bool? gradeNoPrograma,
                bool? gradeNaAlternativa,
                Pasta resultado,
                params string[] avisos)
            {
                _origem = origem;
                _condicoes = new[] { programaGrava, alternativaGrava, gradeNoPrograma, gradeNaAlternativa };
                Resultado = resultado;
                Avisos = avisos;
            }

            public Pasta Resultado { get; }

            public string[] Avisos { get; }

            public bool Vale(Origem origem, params bool[] caso)
            {
                return origem == _origem
                    && _condicoes.Zip(caso, (condicao, valor) => condicao == null || condicao == valor).All(vale => vale);
            }
        }
    }
}
