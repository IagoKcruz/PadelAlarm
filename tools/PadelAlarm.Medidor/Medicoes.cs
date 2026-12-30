using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Medidor
{
    internal static class Medicoes
    {
        private const int Rodadas = 21;
        private const int Aquecimento = 5;

        // Cada uma passa de 300 ms; com 21, a comparacao inteira ficaria longa demais.
        private const int RodadasDasAbas = 9;

        /// <summary>Do inicio da montagem ate a primeira pintura completa, em um processo recem-aberto.</summary>
        public static double AberturaFria()
        {
            Stopwatch relogio = Stopwatch.StartNew();
            using (AppMedido app = new AppMedido(Cenario.Simples(), false))
            {
                AppMedido.Assentar();
                return relogio.Elapsed.TotalMilliseconds;
            }
        }

        public static List<string> Executar(IReadOnlyList<double> aberturasFrias)
        {
            List<string> linhas = new List<string>
            {
                "medida;relativo;mediana_ms;p10_ms;p90_ms;pintando_matriz_ms;invalidate_matriz;invalidate_janela;paint_matriz;paint_janela;area_invalidada_pct;area_pintada_pct"
            };
            List<string> contagens = new List<string>();
            string pasta = Path.Combine(Path.GetTempPath(), "PadelAlarmMedidor-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            try
            {
                using (Referencia referencia = new Referencia())
                {
                    linhas.Add(new Medida("abertura fria, processo novo", aberturasFrias).Resumir());
                    linhas.Add(MedirAberturas(referencia).Resumir());
                    using (AppMedido app = new AppMedido(Cenario.Simples(), false))
                    {
                        AppMedido.Assentar();
                        app.DefinirEdicao(true);
                        linhas.AddRange(MedirAcoes(app, referencia));
                        linhas.Add(MedirDialogo(app, referencia).Resumir());
                        Contar(app, contagens);
                    }

                    // So depois de fechar a outra janela: o WinForms ignora o clique em janela coberta.
                    using (AppMedido app = new AppMedido(Cenario.Simples(), false, pasta))
                    {
                        AppMedido.Assentar();
                        app.DefinirEdicao(true);
                        Point final = app.PontoDe("Terça 09:45-11:00, bip final");
                        linhas.AddRange(MedirEmRodizio(app, referencia, new List<Acao>
                        {
                            new Acao("checkbox, gravando config.json no disco", true, () => app.ClicarNaGrade(final))
                        }));
                    }

                    linhas.AddRange(contagens);
                }
            }
            finally
            {
                Directory.Delete(pasta, true);
            }

            return linhas;
        }

        private static Medida MedirAberturas(Referencia referencia)
        {
            Medida medida = new Medida("abertura quente, janela inteira");
            for (int volta = 0; volta < 10; volta++)
            {
                double base_ = referencia.Medir();
                Stopwatch relogio = Stopwatch.StartNew();
                using (AppMedido app = new AppMedido(Cenario.Simples(), false))
                {
                    AppMedido.Assentar();
                    if (volta >= 3)
                    {
                        medida.Incluir(relogio.Elapsed.TotalMilliseconds, base_, null);
                    }
                }
            }

            return medida;
        }

        private static IEnumerable<string> MedirAcoes(AppMedido app, Referencia referencia)
        {
            // Nomes visiveis com a grade centralizada no horario das 10:00.
            Point final = app.PontoDe("Terça 09:45-11:00, bip final");
            Point outro = app.PontoDe("Quarta 08:30-09:45, bip final");
            Point cadeado = app.PontoDe("Quinta 09:45-11:00, cadeado");
            Point dia = app.PontoDe("Sexta, desativar dia");
            Point manha = app.PontoDe("Sábado, desativar manhã");
            int horario = app.Configuracao.Atual.Grade.Horarios[3].Id;
            bool ligado = false;
            Exigir(app, final);

            List<Acao> acoes = new List<Acao>
            {
                new Acao("atualizar sem mudanca (timer de 30 s)", false, () => AppMedido.Chamar(app.Janela, "Atualizar")),
                new Acao("pintar a grade inteira", false, () => app.Matriz.Refresh()),
                new Acao("checkbox", true, () => app.ClicarNaGrade(final)),
                new Acao("cadeado", true, () => app.ClicarNaGrade(cadeado)),
                new Acao("desativar ou reativar manha", true, () => app.ClicarNaGrade(manha)),
                new Acao("desativar ou reativar dia", true, () => app.ClicarNaGrade(dia)),
                new Acao("aplicar a todos os dias e horarios (servico)", true, () =>
                {
                    app.Grade.AplicarBip(horario, DiaDaSemana.Terca, new AlteracaoDeBip(ligado, null, null, false, true));
                    ligado = !ligado;
                }),
                new Acao("passar o mouse de uma celula a outra", false, () => app.MoverMouse(final), () => app.MoverMouse(outro)),
                new Acao("rolar uma linha", false, () => Rolar(app, -120), () => Rolar(app, 120))
            };

            // A parte, para a troca de aba nao entrar nas outras medidas.
            List<Acao> abas = new List<Acao>
            {
                new Acao(
                    "abrir a aba Cadastro depois de aplicar a todos",
                    false,
                    () => app.AbrirAba("CadastroDeHorarios"),
                    () =>
                    {
                        app.AbrirAba("Grade");
                        app.Grade.AplicarBip(horario, DiaDaSemana.Terca, new AlteracaoDeBip(ligado, null, null, false, true));
                        ligado = !ligado;
                    })
            };
            List<string> linhas = MedirEmRodizio(app, referencia, acoes)
                .Concat(MedirEmRodizio(app, referencia, abas, RodadasDasAbas))
                .ToList();
            app.AbrirAba("Grade");
            return linhas;
        }

        private static IEnumerable<string> MedirEmRodizio(
            AppMedido app,
            Referencia referencia,
            List<Acao> acoes,
            int rodadas = Rodadas)
        {
            Contador contador = app.Contador;
            // Em rodizio, e nao uma acao inteira por vez: um engasgo do PC atinge todas, e nao so uma.
            for (int rodada = 0; rodada < Aquecimento + rodadas; rodada++)
            {
                foreach (Acao acao in acoes)
                {
                    acao.Preparar();
                    AppMedido.Assentar();
                    double tempoDeReferencia = referencia.Medir();
                    contador.Zerar();
                    object antes = app.Configuracao.Atual;
                    long inicio = Stopwatch.GetTimestamp();
                    acao.Executar();
                    AppMedido.Assentar();
                    double tempo = (Stopwatch.GetTimestamp() - inicio) * 1000.0 / Stopwatch.Frequency;
                    Contador.Contagem contagem = contador.Zerar();
                    if (acao.Altera && ReferenceEquals(antes, app.Configuracao.Atual))
                    {
                        throw new InvalidOperationException("A acao nao teve efeito: " + acao.Nome);
                    }

                    if (rodada >= Aquecimento)
                    {
                        acao.Medida.Incluir(
                            tempo, tempoDeReferencia, contagem);
                    }
                }
            }

            return acoes.Select(acao => acao.Medida.Resumir()).ToList();
        }

        /// <summary>Do clique em Salvar ate a janela principal terminar de pintar, com a mensagem de resultado.</summary>
        private static Medida MedirDialogo(AppMedido app, Referencia referencia)
        {
            Medida medida = new Medida("aplicar a todos pelo dialogo, de Salvar ate pintar");
            ContextMenuStrip menu = AppMedido.AcharMenu(app.TelaDaGrade);
            Point pontinhos = app.PontoDe("Terça 09:45-11:00, opções");
            for (int volta = 0; volta < 14; volta++)
            {
                Stopwatch relogio = new Stopwatch();
                double tempoDeReferencia = 0;
                app.MoverMouse(new Point(2, 2));
                AppMedido.Assentar();
                app.ClicarNaGrade(pontinhos);
                ToolStripItem item = AppMedido.AcharItem(menu, "Configurar os bips");
                menu.Close();
                Contador contador = app.Contador;
                AppMedido.ComJanelaModal(item.PerformClick, dialogo =>
                {
                    CheckBox chave = AppMedido.Todos(dialogo).OfType<CheckBox>().First();
                    chave.Checked = !chave.Checked;
                    AppMedido.Achar(dialogo, "EscopoGrade").Controls.OfType<RadioButton>().Last().Checked = true;
                    AppMedido.Assentar();
                    tempoDeReferencia = referencia.Medir();
                    contador.Zerar();
                    relogio.Start();
                    AppMedido.Clicar(AppMedido.Achar(dialogo, "Salvar"));
                });
                AppMedido.Assentar();
                relogio.Stop();
                Contador.Contagem contagem = contador.Zerar();
                if (volta >= 3)
                {
                    medida.Incluir(relogio.Elapsed.TotalMilliseconds, tempoDeReferencia, contagem);
                }
            }

            return medida;
        }

        private static void Rolar(AppMedido app, int delta)
        {
            Point centro = app.Matriz.PointToScreen(new Point(200, 300));
            Nativo.SendMessage(app.Matriz.Handle, Nativo.WmMouseWheel, new IntPtr(delta << 16), Nativo.Juntar(centro));
        }

        /// <summary>Se o clique nao chegasse na celula, a medida seria de uma acao que nao fez nada.</summary>
        private static void Exigir(AppMedido app, Point ponto)
        {
            for (int volta = 0; volta < 2; volta++)
            {
                int antes = ContarAlteradas(app);
                app.ClicarNaGrade(ponto);
                AppMedido.Assentar();
                if (antes == ContarAlteradas(app))
                {
                    throw new InvalidOperationException("O clique no checkbox nao mudou nada.");
                }
            }
        }

        private static int ContarAlteradas(AppMedido app)
        {
            return app.Configuracao.Atual.Grade.Celulas.Count(celula => celula.PossuiAlteracao);
        }

        private static void Contar(AppMedido app, List<string> linhas)
        {
            linhas.Add(string.Empty);
            linhas.Add("contagem;valor");
            linhas.Add("controles filhos da matriz;" + (AppMedido.Todos(app.Matriz).Count() - 1));
            linhas.Add("controles na tela da grade, com ela;" + AppMedido.Todos(app.TelaDaGrade).Count());
            linhas.Add("controles na janela inteira;" + AppMedido.Todos(app.Janela).Count());
            linhas.Add("janelas do Windows (HWND) dentro da janela;" + Nativo.ContarJanelasFilhas(app.Janela.Handle));
            linhas.Add("partes clicaveis da matriz;" + app.Matriz.AccessibilityObject.GetChildCount());
            int antes = Nativo.ContarObjetos(true);
            for (int volta = 0; volta < 200; volta++)
            {
                app.Matriz.Refresh();
            }

            linhas.Add("objetos GDI do processo, antes e depois de 200 pinturas;" + antes + " e " + Nativo.ContarObjetos(true));
            linhas.Add("tamanho da matriz;" + app.Matriz.Width + "x" + app.Matriz.Height);
        }

        private sealed class Acao
        {
            private readonly Action _preparar;

            public Acao(string nome, bool altera, Action executar, Action preparar = null)
            {
                Nome = nome;
                Altera = altera;
                Medida = new Medida(nome);
                Executar = executar;
                _preparar = preparar;
            }

            public string Nome { get; }

            public bool Altera { get; }

            public Medida Medida { get; }

            public Action Executar { get; }

            public void Preparar()
            {
                _preparar?.Invoke();
            }
        }

        private sealed class Medida
        {
            private readonly string _nome;
            private readonly List<double> _tempos = new List<double>();
            private readonly List<double> _relativos = new List<double>();
            private readonly List<Contador.Contagem> _contagens = new List<Contador.Contagem>();

            public Medida(string nome, IEnumerable<double> tempos = null)
            {
                _nome = nome;
                _tempos.AddRange(tempos ?? new double[0]);
            }

            public void Incluir(double tempo, double referencia, Contador.Contagem contagem)
            {
                _tempos.Add(tempo);
                _relativos.Add(tempo / referencia);
                if (contagem != null)
                {
                    _contagens.Add(contagem);
                }
            }

            public string Resumir()
            {
                List<string> campos = new List<string>
                {
                    _nome,
                    _relativos.Count == 0 ? string.Empty : Numero(Percentil(_relativos, 0.5)),
                    Numero(Percentil(_tempos, 0.5)),
                    Numero(Percentil(_tempos, 0.1)),
                    Numero(Percentil(_tempos, 0.9))
                };
                if (_contagens.Count > 0)
                {
                    campos.Add(Mediana(item => item.MilissegundosPintandoAMatriz));
                    campos.Add(Mediana(item => item.InvalidateNaMatriz));
                    campos.Add(Mediana(item => item.InvalidateNaJanela));
                    campos.Add(Mediana(item => item.PinturasDaMatriz));
                    campos.Add(Mediana(item => item.PinturasNaJanela));
                    campos.Add(Mediana(item => item.AreaInvalidada));
                    campos.Add(Mediana(item => item.AreaPintada));
                }

                return string.Join(";", campos);
            }

            private string Mediana(Func<Contador.Contagem, double> campo)
            {
                return Numero(Percentil(_contagens.Select(campo).ToList(), 0.5));
            }

            private static double Percentil(List<double> valores, double posicao)
            {
                List<double> ordenados = valores.OrderBy(valor => valor).ToList();
                return ordenados[(int)Math.Round((ordenados.Count - 1) * posicao)];
            }

            private static string Numero(double valor)
            {
                return valor.ToString("0.##", CultureInfo.InvariantCulture);
            }
        }
    }
}
