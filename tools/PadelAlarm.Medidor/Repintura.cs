using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Medidor
{
    /// <summary>
    /// Procura sobra de repintura parcial, que as capturas nao veem porque pintam sempre tudo. Guarda o que estaria na tela,
    /// copia para la so a regiao que o Windows mandou pintar em cada WM_PAINT e, no fim da acao, compara com uma pintura
    /// completa. Pintar direto por cima daria erro falso: o texto nao obedece ao recorte, so a copia final obedece.
    /// </summary>
    internal sealed class Repintura
    {
        private const double AreaMaxima = 25;

        // Fora da regiao pintada fica esta cor: copiar um pedaco que a grade nao desenhou aparece como diferenca.
        private static readonly Color NaoPintado = Color.Magenta;

        private readonly AppMedido _app;
        private readonly string _cenario;
        private readonly string _pasta;
        private int[] _naTela;
        private Size _tamanho;
        private int _falhas;
        private int _acoes;
        private bool _comMensagem;

        private Repintura(AppMedido app, string cenario, string pasta)
        {
            _app = app;
            _cenario = cenario;
            _pasta = pasta;
            _app.Contador.MatrizVaiPintar += (remetente, argumentos) => CopiarRegiao();
        }

        /// <summary>Codigo 0 so se nenhuma acao deixar sobra, pintar mais de uma vez ou passar da area maxima.</summary>
        public static int Executar(string pasta)
        {
            Directory.CreateDirectory(pasta);
            foreach (string antiga in Directory.GetFiles(pasta, "*.png"))
            {
                File.Delete(antiga);
            }

            Console.OutputEncoding = System.Text.Encoding.UTF8;
            int acoes = 0;
            int falhas = 0;
            foreach (bool estreita in new[] { false, true })
            {
                using (AppMedido app = new AppMedido(Cenario.Variada(), false))
                {
                    AppMedido.Assentar();
                    if (estreita)
                    {
                        // Menor que o minimo: a janela para na largura minima dela.
                        app.Janela.Size = new Size(100, app.Janela.Height);
                        AppMedido.Assentar();
                        AppMedido.Chamar(app.TelaDaGrade, "CentralizarAgora");
                    }

                    Repintura repintura = new Repintura(app, estreita ? "estreita" : "normal", pasta);
                    repintura.Percorrer();
                    acoes += repintura._acoes;
                    falhas += repintura._falhas;
                }
            }

            Console.WriteLine(acoes + " acoes, " + falhas + " com falha");
            return acoes > 0 && falhas == 0 ? 0 : 1;
        }

        private void Percorrer()
        {
            IGradeService grade = _app.Grade;
            PararAtualizacaoSozinha();
            _app.Contador.SegurarMouse = true;
            _app.DefinirEdicao(true);

            // O horario das 09:45 esta em andamento na segunda; terca e vizinha dele.
            Clicar("Terça 09:45-11:00, bip final", true);
            Clicar("Terça 09:45-11:00, bip final", true);
            Clicar("Terça 09:45-11:00, bip pré-final", true);
            Clicar("Terça 09:45-11:00, todos os bips", true);

            // Em celula ja alterada, para mudar um bip e nada mais.
            Clicar("Terça 09:45-11:00, bip pré-final", true);
            Clicar("Terça 09:45-11:00, bip pré-final", true);
            Clicar("Terça 09:45-11:00, cadeado", true);
            Clicar("Terça 09:45-11:00, cadeado", true);
            Clicar("Segunda 09:45-11:00, bip final", true);
            Clicar("Segunda 09:45-11:00, cadeado", true);
            Clicar("Segunda 08:30-09:45, cadeado", true);
            Clicar("Segunda 11:00-12:15, todos os bips", true);
            Clicar("Quinta 09:45-11:00, cadeado", true);
            Clicar("Sábado 09:45-11:00, cadeado", true);
            Clicar("Domingo 11:00-12:15, bip final", true);

            foreach (string bloco in new[] { "Quarta, desativar manhã", "Sexta, desativar dia", "Segunda, desativar dia" })
            {
                Clicar(bloco, true);
                Clicar(bloco, true);
            }

            Clicar("Sábado, desativar tarde", true);
            Clicar("Domingo, desativar manhã", true);

            // Cliques seguidos, com a mensagem do anterior ainda na tela: some junto com a mudanca, em uma pintura so.
            Clicar("Sexta, desativar dia", false);
            _comMensagem = true;
            Clicar("Terça 08:30-09:45, bip final", false);
            Clicar("Sexta, desativar dia", false);
            Clicar("Terça 08:30-09:45, cadeado", false);
            Clicar("Terça 08:30-09:45, cadeado", false);
            _comMensagem = false;

            Mover("mouse no menu", _app.PontoDe("Terça 09:45-11:00, opções"));
            Mover("mouse no menu ao lado", _app.PontoDe("Quarta 09:45-11:00, opções"));
            Mover("mouse no cabecalho", _app.PontoDe("Quarta, desativar tarde"));
            Mover("mouse no checkbox", _app.PontoDe("Quarta 09:45-11:00, bip final"));
            Mover("mouse no menu outra vez", _app.PontoDe("Quarta 09:45-11:00, opções"));
            Fazer("mouse saiu", false, _app.TirarMouse);
            Mover("mouse no cabecalho outra vez", _app.PontoDe("Sexta, desativar dia"));
            Clicar("Sexta, desativar dia", true);
            Clicar("Sexta, desativar dia", true);
            Mover("mouse no menu antes de atualizar", _app.PontoDe("Quarta 09:45-11:00, opções"));
            Atualizar("atualizar sem mudanca, com realce");
            Atualizar("atualizar sem mudanca");

            FazerNoDialogo("Terça 11:00-12:15", false);
            FazerNoDialogo("Terça 11:00-12:15", true);

            Fazer("servico: minutos em um dia", false, () => grade.AplicarBip(5, DiaDaSemana.Quarta, new AlteracaoDeBip(minutosPreFinal: 7)));
            Fazer("servico: outros minutos no mesmo dia", false, () => grade.AplicarBip(5, DiaDaSemana.Quarta, new AlteracaoDeBip(minutosPreFinal: 8)));
            Fazer("servico: pre-final que nao cabe", false, () => grade.AplicarBip(5, DiaDaSemana.Quinta, new AlteracaoDeBip(minutosPreFinal: 74)));
            Fazer("servico: horario proprio em linha com faixa", false, () => grade.AlterarHorarioNoDia(5, DiaDaSemana.Quarta, Hora(11, 5), Hora(12, 5)));
            Fazer("servico: horario proprio mudado", false, () => grade.AlterarHorarioNoDia(5, DiaDaSemana.Quarta, Hora(11, 10), Hora(12, 5)));
            Fazer("servico: volta ao molde", false, () => grade.VoltarAoMolde(5, DiaDaSemana.Quarta));
            Fazer("servico: ultimo dia proprio sai e a linha encolhe", false, () => grade.VoltarAoMolde(5, DiaDaSemana.Quinta));
            Fazer("servico: linha ganha faixa", false, () => grade.AlterarHorarioNoDia(6, DiaDaSemana.Segunda, Hora(12, 20), Hora(13, 25)));
            Fazer("servico: molde do horario", false, () => grade.AtualizarHorario(7, Hora(13, 35), Hora(14, 40)));
            Fazer("servico: dois dias antes de pintar", false, () =>
            {
                grade.DefinirCadeado(5, DiaDaSemana.Segunda, true);
                grade.DefinirCadeado(6, DiaDaSemana.Domingo, true);
            });
            Fazer("servico: replicar", false, () => grade.ReplicarParaSemana(new[] { 4, 5 }));
            Fazer("padrao global", false, () => _app.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(false, true, 12))));
            Fazer("padrao global: pre-final que nao cabe", false, () => _app.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(true, true, 75))));

            Fazer("padrao global: so os minutos", false, () => _app.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(true, true, 74))));
            Fazer("servico: horario volta ao padrao global", false, () => grade.RestaurarPadraoDoHorario(5));
            Fazer("servico: uma celula desligada", false, () => grade.DefinirTodosOsBipsDaCelula(5, DiaDaSemana.Quinta, false));
            Fazer("padrao global: tudo desligado", false, () => _app.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(false, false, 10))));

            // Desligar o que o padrao ja desliga tira a marca de alteracao sem mudar nenhum bip.
            Fazer("servico: so a marca de alteracao", false, () => grade.DefinirTodosOsBipsDaCelula(5, DiaDaSemana.Quinta, false));

            Rolagem(13);
            ClicarNaLinhaCortada(true);
            ClicarNaLinhaCortada(false);
            Fazer("rolar", false, () => Rolar(_app.Matriz, 40));

            Fazer("virada de horario", false, () =>
            {
                _app.Relogio.Agora = Cenario.Agora.Date.AddHours(11);
                AppMedido.Chamar(_app.Janela, "Atualizar");
            });
            Fazer("centralizar", false, () => AppMedido.Chamar(_app.TelaDaGrade, "CentralizarAgora"));
            Clicar("Terça 11:00-12:15, bip final", true);
            Fazer("virada de dia", false, () =>
            {
                _app.Relogio.Agora = Cenario.Agora.Date.AddDays(1).AddHours(11);
                AppMedido.Chamar(_app.Janela, "Atualizar");
            });
            Fazer("intervalo da noite", false, () =>
            {
                _app.Relogio.Agora = Cenario.Agora.Date.AddDays(1).AddHours(23.8);
                AppMedido.Chamar(_app.Janela, "Atualizar");
            });
            Fazer("virada de dia no intervalo", false, () =>
            {
                _app.Relogio.Agora = Cenario.Agora.Date.AddDays(2).AddHours(3);
                AppMedido.Chamar(_app.Janela, "Atualizar");
            });
            Fazer("horario novo", false, () => grade.AdicionarHorario(Hora(4, 0), Hora(5, 0)));
            Fazer("horario removido", false, () => grade.RemoverHorario(9));
            Fazer("edicao desligada", false, () => _app.DefinirEdicao(false));
            Fazer("servico com a edicao desligada", false, () => grade.DesativarDia(DiaDaSemana.Quinta));
        }

        /// <summary>A atualizacao de 30 em 30 segundos cairia no meio de uma acao qualquer. Sem o campo, so ha esse ruido.</summary>
        private void PararAtualizacaoSozinha()
        {
            FieldInfo campo = _app.Janela.GetType().GetField("_timer", BindingFlags.Instance | BindingFlags.NonPublic);
            (campo?.GetValue(_app.Janela) as Timer)?.Stop();
        }

        private static TimeSpan Hora(int hora, int minuto)
        {
            return new TimeSpan(hora, minuto, 0);
        }

        private void Clicar(string alvo, bool areaLimitada)
        {
            Point ponto = _app.PontoDe(alvo);
            Rectangle visivel = _app.Matriz.ClientRectangle;
            if (!visivel.Contains(ponto))
            {
                throw new InvalidOperationException("Fora da parte visivel, em " + _cenario + ": " + alvo);
            }

            object antes = _app.Configuracao.Atual;
            Fazer(alvo, areaLimitada, () => _app.ClicarNaGrade(ponto));
            if (ReferenceEquals(antes, _app.Configuracao.Atual))
            {
                throw new InvalidOperationException("O clique nao mudou nada: " + alvo);
            }
        }

        private void Mover(string nome, Point ponto)
        {
            Fazer(nome, false, () => _app.MoverMouse(ponto));
        }

        private void Atualizar(string nome)
        {
            Fazer(nome, false, () => AppMedido.Chamar(_app.Janela, "Atualizar"));
        }

        private void FazerNoDialogo(string celula, bool todaAGrade)
        {
            ContextMenuStrip menu = AppMedido.AcharMenu(_app.TelaDaGrade);
            _app.ClicarNaGrade(_app.PontoDe(celula + ", opções"));
            ToolStripItem item = AppMedido.AcharItem(menu, "Configurar os bips");
            menu.Close();
            _app.MoverMouse(new Point(2, 2));
            Fazer("dialogo, " + (todaAGrade ? "toda a grade" : "uma celula"), false, () => AppMedido.ComJanelaModal(item.PerformClick, dialogo =>
            {
                CheckBox chave = AppMedido.Todos(dialogo).OfType<CheckBox>().First();
                chave.Checked = !chave.Checked;
                if (todaAGrade)
                {
                    AppMedido.Achar(dialogo, "EscopoGrade").Controls.OfType<RadioButton>().Last().Checked = true;
                }

                AppMedido.Clicar(AppMedido.Achar(dialogo, "Salvar"));
            }));
        }

        private void Rolagem(int pixels)
        {
            Fazer("rolar " + pixels + " pixels", false, () => Rolar(_app.Matriz, pixels));
        }

        private static void Rolar(Control matriz, int pixels)
        {
            Control barra = matriz.Controls[0];
            PropertyInfo valor = barra.GetType().GetProperty("Valor");
            valor.SetValue(barra, (int)valor.GetValue(barra) + pixels);
        }

        /// <summary>A linha que passa por baixo do cabecalho, ou a que sai pelo fim da tela.</summary>
        private void ClicarNaLinhaCortada(bool emCima)
        {
            int cabecalho = _app.PontoDe("Terça, desativar tarde").Y + 16;
            int limite = _app.Matriz.ClientSize.Height;
            for (int tentativa = 0; tentativa < 30; tentativa++)
            {
                foreach (Horario horario in _app.Configuracao.Atual.Grade.Horarios)
                {
                    Point todos = _app.PontoDe("Quarta " + horario + ", todos os bips");
                    Point preFinal = _app.PontoDe("Quarta " + horario + ", bip pré-final");
                    bool cortada = emCima
                        ? todos.Y < cabecalho && preFinal.Y > cabecalho
                        : todos.Y > cabecalho && todos.Y < limite && preFinal.Y > limite;
                    if (cortada)
                    {
                        Clicar("Quarta " + horario + (emCima ? ", bip pré-final" : ", todos os bips"), true);
                        return;
                    }
                }

                Rolar(_app.Matriz, tentativa < 15 ? 7 : -14);
                AppMedido.Assentar();
            }

            throw new InvalidOperationException("Nenhuma linha cortada em " + _cenario);
        }

        private void Fazer(string nome, bool areaLimitada, Action acao)
        {
            if (!_comMensagem)
            {
                // A mensagem flutuante cobre parte da grade: a repintura do que ela descobre entraria na conta da acao.
                _app.Achar("ResultadoDaAcao").Visible = false;
            }

            AppMedido.Assentar();
            _tamanho = _app.Matriz.ClientSize;
            _naTela = Pintar(new Rectangle(Point.Empty, _tamanho));
            _app.Contador.Zerar();
            acao();
            AppMedido.Assentar();
            Contador.Contagem contagem = _app.Contador.Zerar();
            string sobra = CompararComCompleta(nome);
            List<string> problemas = new List<string>();
            if (sobra != null)
            {
                problemas.Add("SOBRA " + sobra);
            }

            if (contagem.PinturasDaMatriz > 1)
            {
                problemas.Add("MAIS DE UMA PINTURA");
            }

            if (areaLimitada && contagem.AreaPintada > AreaMaxima)
            {
                problemas.Add("AREA ACIMA DE " + AreaMaxima + "%");
            }

            _acoes++;
            _falhas += problemas.Count == 0 ? 0 : 1;
            Console.WriteLine(string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "{0,-9} {1,-52} pinturas {2}  chamadas {3}  area {4,5:0.0}%  {5}",
                _cenario,
                nome,
                contagem.PinturasDaMatriz,
                contagem.InvalidateNaMatriz,
                contagem.AreaPintada,
                problemas.Count == 0 ? "ok" : string.Join("; ", problemas)));
        }

        private void CopiarRegiao()
        {
            if (_naTela == null || _app.Matriz.ClientSize != _tamanho)
            {
                // Mudou de tamanho no meio da acao: o Windows repinta tudo.
                _tamanho = _app.Matriz.ClientSize;
                _naTela = new int[_tamanho.Width * _tamanho.Height];
            }

            IntPtr identificador = Nativo.CreateRectRgn(0, 0, 0, 0);
            try
            {
                Nativo.GetUpdateRgn(_app.Matriz.Handle, identificador, false);
                using (Region regiao = Region.FromHrgn(identificador))
                using (Matrix semMudanca = new Matrix())
                {
                    Rectangle[] partes = regiao.GetRegionScans(semMudanca).Select(Rectangle.Truncate).ToArray();
                    if (partes.Length == 0)
                    {
                        return;
                    }

                    int[] pintado = Pintar(partes.Aggregate(Rectangle.Union));
                    foreach (Rectangle parte in partes)
                    {
                        Rectangle dentro = Rectangle.Intersect(parte, new Rectangle(Point.Empty, _tamanho));
                        for (int y = dentro.Top; y < dentro.Bottom; y++)
                        {
                            int inicio = (y * _tamanho.Width) + dentro.Left;
                            Array.Copy(pintado, inicio, _naTela, inicio, dentro.Width);
                        }
                    }
                }
            }
            finally
            {
                Nativo.DeleteObject(identificador);
            }
        }

        /// <summary>
        /// O mesmo que o WinForms faz no WM_PAINT: fundo e desenho em um buffer com o recorte da area invalida. Direto em um
        /// Bitmap levaria mais de meio segundo, porque cada texto copiaria a imagem inteira.
        /// </summary>
        private int[] Pintar(Rectangle recorte)
        {
            using (BufferedGraphicsContext contexto = new BufferedGraphicsContext())
            using (Graphics daJanela = _app.Matriz.CreateGraphics())
            using (BufferedGraphics buffer = contexto.Allocate(daJanela, new Rectangle(Point.Empty, _tamanho)))
            using (Bitmap imagem = new Bitmap(_tamanho.Width, _tamanho.Height, PixelFormat.Format32bppRgb))
            {
                buffer.Graphics.Clear(NaoPintado);
                foreach (string metodo in new[] { "OnPaintBackground", "OnPaint" })
                {
                    GraphicsState estado = buffer.Graphics.Save();
                    buffer.Graphics.SetClip(recorte);
                    _app.Matriz.GetType()
                        .GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(_app.Matriz, new object[] { new PaintEventArgs(buffer.Graphics, recorte) });
                    buffer.Graphics.Restore(estado);
                }

                using (Graphics copia = Graphics.FromImage(imagem))
                {
                    buffer.Render(copia);
                }

                return Ler(imagem);
            }
        }

        private string CompararComCompleta(string nome)
        {
            int[] completa = Pintar(new Rectangle(Point.Empty, _tamanho));
            int total = 0;
            Rectangle area = Rectangle.Empty;

            // A barra de rolagem, encostada na direita, e outra janela e se pinta sozinha.
            int largura = _app.Matriz.Controls[0].Left;
            for (int y = 0; y < _tamanho.Height; y++)
            {
                for (int x = 0; x < largura; x++)
                {
                    int indice = (y * _tamanho.Width) + x;
                    if (completa[indice] != _naTela[indice])
                    {
                        Rectangle ponto = new Rectangle(x, y, 1, 1);
                        area = total++ == 0 ? ponto : Rectangle.Union(area, ponto);
                    }
                }
            }

            if (total == 0)
            {
                return null;
            }

            string arquivo = _cenario + "-" + _acoes.ToString("00") + "-"
                + new string(nome.Select(letra => letra < 128 && char.IsLetterOrDigit(letra) ? letra : '-').ToArray());
            Gravar(_naTela, Path.Combine(_pasta, arquivo + "-parcial.png"));
            Gravar(completa, Path.Combine(_pasta, arquivo + "-completa.png"));
            return total + " pixels em " + area;
        }

        private static int[] Ler(Bitmap imagem)
        {
            BitmapData dados = imagem.LockBits(
                new Rectangle(Point.Empty, imagem.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            int[] pixels = new int[imagem.Width * imagem.Height];
            Marshal.Copy(dados.Scan0, pixels, 0, pixels.Length);
            imagem.UnlockBits(dados);

            // O byte que sobra nao aparece na tela, e o texto do Windows o zera.
            for (int indice = 0; indice < pixels.Length; indice++)
            {
                pixels[indice] &= 0xFFFFFF;
            }

            return pixels;
        }

        private void Gravar(int[] pixels, string arquivo)
        {
            using (Bitmap imagem = new Bitmap(_tamanho.Width, _tamanho.Height, PixelFormat.Format32bppRgb))
            {
                BitmapData dados = imagem.LockBits(
                    new Rectangle(Point.Empty, _tamanho), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                Marshal.Copy(pixels, 0, dados.Scan0, pixels.Length);
                imagem.UnlockBits(dados);
                imagem.Save(arquivo, ImageFormat.Png);
            }
        }
    }
}
