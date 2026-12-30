using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Medidor
{
    /// <summary>PNG de cada tela, dialogo e menu. Os nomes nao podem mudar: a comparacao e por nome de arquivo.</summary>
    internal static class Capturas
    {
        private static readonly string[] Abas =
            { "Grade", "CadastroDeHorarios", "ConfiguracaoGeral", "RegistroDeBips", "Regras" };

        private static readonly string[] Log =
        {
            "07:05:00  TOCOU      pré-final de quadra do horário 06:00-07:15 (bip-simples.wav)",
            "07:15:00  TOCOU      final de quadra do horário 06:00-07:15 (bip-duplo.wav)",
            "08:20:00  NAO TOCOU  pré-final de quadra do horário 07:15-08:30, previsto para 04/01 08:20: o PadelAlarm estava pausado",
            "08:30:01  FALHA      Não tocou o final de quadra do horário 07:15-08:30 (bip-duplo.wav): O arquivo de som não existe: bip-duplo.wav"
        };

        private static string _pasta;

        public static void Executar(string pasta)
        {
            _pasta = pasta;
            Directory.CreateDirectory(pasta);
            foreach (string antiga in Directory.GetFiles(pasta, "*.png"))
            {
                File.Delete(antiga);
            }

            FotografarTelas();
            FotografarGrade();
            FotografarDialogos();
            FotografarAvisos();
            FotografarAbasAtrasadas();
            Console.WriteLine(Directory.GetFiles(pasta, "*.png").Length + " imagens em " + pasta);
        }

        private static AppMedido Abrir(ConfiguracaoDoApp configuracao)
        {
            AppMedido app = new AppMedido(configuracao, true, null, Log);
            Dimensionar(app, app.Janela.Width, app.Janela.Height);
            return app;
        }

        private static void FotografarTelas()
        {
            using (AppMedido app = Abrir(Cenario.Variada()))
            {
                foreach (bool editando in new[] { false, true })
                {
                    app.DefinirEdicao(editando);
                    string modo = editando ? "editando" : "travado";
                    foreach (string aba in Abas)
                    {
                        app.AbrirAba(aba);
                        Fotografar(app.Janela, "tela-" + aba + "-" + modo);
                    }
                }

                // Altura que mostra o fim das telas com rolagem.
                app.DefinirEdicao(false);
                Dimensionar(app, app.Janela.Width, 1900);
                foreach (string aba in Abas)
                {
                    app.AbrirAba(aba);
                    Fotografar(app.Janela, "alta-" + aba);
                }

                Dimensionar(app, 100, 100);
                foreach (bool editando in new[] { false, true })
                {
                    app.DefinirEdicao(editando);
                    foreach (string aba in Abas)
                    {
                        app.AbrirAba(aba);
                        Fotografar(app.Janela, "minima-" + aba + "-" + (editando ? "editando" : "travado"));
                    }
                }
            }
        }

        private static void FotografarGrade()
        {
            using (AppMedido app = Abrir(Cenario.Variada()))
            {
                app.DefinirEdicao(true);
                Rolar(app, 30);
                Fotografar(app.Janela, "grade-topo");
                foreach (string alvo in new[]
                {
                    "Segunda, desativar dia", "Terça 06:00-07:15, bip final", "Terça 06:00-07:15, cadeado",
                    "Terça 06:00-07:15, opções"
                })
                {
                    app.MoverMouse(app.PontoDe(alvo));
                    Fotografar(app.Matriz, "grade-mouse-" + Limpar(alvo));
                }

                // Nas de cima o Windows ja tirou o mouse da grade antes da foto; nestas o realce aparece.
                app.Contador.SegurarMouse = true;
                foreach (string alvo in new[] { "Segunda, desativar dia", "Terça 06:00-07:15, opções", "Quinta 09:45-11:00, opções" })
                {
                    app.MoverMouse(app.PontoDe(alvo));
                    Fotografar(app.Matriz, "grade-realce-" + Limpar(alvo));
                }

                app.TirarMouse();
                app.Contador.SegurarMouse = false;

                app.MoverMouse(new Point(2, 2));
                Acionar(app, "Terça 06:00-07:15, bip final", "grade-acao-checkbox");
                Acionar(app, "Terça 06:00-07:15, todos os bips", "grade-acao-todos");
                Acionar(app, "Quinta 06:00-07:15, cadeado", "grade-acao-cadeado-fechado");
                Acionar(app, "Segunda 06:00-07:15, cadeado", "grade-acao-cadeado-aberto");
                Acionar(app, "Segunda, desativar dia", "grade-acao-desativar-dia");
                Acionar(app, "Segunda, desativar dia", "grade-acao-reativar-dia");
                Acionar(app, "Sexta, desativar tarde", "grade-acao-desativar-tarde");
                Rolar(app, -30);
                Fotografar(app.Janela, "grade-fim");
                app.DefinirEdicao(false);
                Fotografar(app.Janela, "grade-fim-travada");

                app.DefinirEdicao(true);
                AppMedido.Clicar(app.Achar("PausarOuRetomarOsBips"));
                AppMedido.Assentar();
                Fotografar(app.Janela, "janela-pausada");
            }

            using (AppMedido app = Abrir(new ConfiguracaoDoApp()))
            {
                Fotografar(app.Janela, "vazio-Grade");
                app.AbrirAba("CadastroDeHorarios");
                Fotografar(app.Janela, "vazio-CadastroDeHorarios");
            }

            using (AppMedido app = Abrir(Cenario.Simples()))
            {
                app.Relogio.Agora = new DateTime(2027, 1, 5, 23, 45, 0);
                AppMedido.Chamar(app.Janela, "Atualizar");
                Fotografar(app.Janela, "grade-simples-intervalo-da-noite");
            }
        }

        private static void FotografarDialogos()
        {
            using (AppMedido app = Abrir(Cenario.Variada()))
            {
                app.DefinirEdicao(true);
                Rolar(app, 30);
                ContextMenuStrip menu = AppMedido.AcharMenu(app.TelaDaGrade);
                foreach (string celula in new[] { "Terça 06:00-07:15", "Terça 07:15-08:30", "Segunda 06:00-07:15" })
                {
                    app.ClicarNaGrade(app.PontoDe(celula + ", opções"));
                    Fotografar(menu, "menu-" + Limpar(celula));
                    ToolStripItem bips = AppMedido.AcharItem(menu, "Configurar os bips");
                    ToolStripItem periodo = AppMedido.AcharItem(menu, "Mudar início e fim neste dia");
                    menu.Close();
                    AppMedido.ComJanelaModal(bips.PerformClick, dialogo => FotografarDialogoDoBip(dialogo, Limpar(celula)));
                    AppMedido.ComJanelaModal(periodo.PerformClick, dialogo => FotografarDialogoDeHorario(dialogo, "dialogo-horario-do-dia-" + Limpar(celula)));
                }

                app.AbrirAba("CadastroDeHorarios");
                AppMedido.ComJanelaModal(
                    () => AppMedido.Clicar(app.Achar("AdicionarHorario")),
                    dialogo => FotografarDialogoDeHorario(dialogo, "dialogo-horario-novo"));
                AppMedido.ComJanelaModal(
                    () => AppMedido.Clicar(app.Achar("Alterar-2")),
                    dialogo => FotografarDialogoDeHorario(dialogo, "dialogo-horario-alterar"));
                AppMedido.ComJanelaModal(
                    () => AppMedido.Clicar(app.Achar("Remover-2")),
                    dialogo => Fotografar(dialogo, "mensagem-remover"));
                AppMedido.ComJanelaModal(
                    () => AppMedido.Chamar(app.Aplicativo, "AlternarPausaPelaBandeja"),
                    dialogo => Fotografar(dialogo, "mensagem-pausar"));
                AppMedido.ComJanelaModal(
                    () => AppMedido.Chamar(app.Aplicativo, "Desligar"),
                    dialogo => Fotografar(dialogo, "mensagem-desligar"));

                ContextMenuStrip daBandeja = AppMedido.AcharMenu(app.Aplicativo);
                daBandeja.Show(new Point(10, 10));
                Fotografar(daBandeja, "menu-da-bandeja");
                daBandeja.Close();
            }
        }

        private static void FotografarAvisos()
        {
            using (AppMedido app = Abrir(Cenario.ComAvisos()))
            {
                foreach (string aba in Abas.Take(3))
                {
                    app.AbrirAba(aba);
                    Fotografar(app.Janela, "avisos-" + aba);
                }

                app.AbrirAba("CadastroDeHorarios");
                app.DefinirEdicao(true);
                Fotografar(app.Janela, "avisos-CadastroDeHorarios-editando");
                AppMedido.ComJanelaModal(
                    () => AppMedido.Clicar(app.Achar("ConfigurarParaOsDiasDaSemana")),
                    dialogo => Fotografar(dialogo, "b5-pergunta-simples"));
                AppMedido.ComJanelaModal(
                    () => AppMedido.Clicar(app.Achar("ConfigurarParaOsDiasDaSemana")),
                    dialogo => ((Button)dialogo.AcceptButton).PerformClick());
                Fotografar(app.Janela, "b5-depois-de-replicar");
            }

            using (AppMedido app = Abrir(Cenario.Variada()))
            {
                app.AbrirAba("CadastroDeHorarios");
                app.DefinirEdicao(true);
                Marcar(app, true, 1, 2, 4);
                Fotografar(app.Janela, "b5-marcados");
                AppMedido.ComJanelaModal(
                    () => AppMedido.Clicar(app.Achar("ConfigurarParaOsDiasDaSemana")),
                    dialogo => Fotografar(dialogo, "b5-pergunta-completa"));
                Marcar(app, true, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14);
                app.Achar("Marcar-3").Focus();
                Dimensionar(app, 100, 100);
                Fotografar(app.Janela, "b5-minima-14-marcados");
            }
        }

        /// <summary>
        /// Aba que estava escondida durante uma mudanca. O par "-recem-aberto" e um app novo com a mesma configuracao: as
        /// duas imagens tem de ser iguais entre si.
        /// </summary>
        private static void FotografarAbasAtrasadas()
        {
            ConfiguracaoDoApp depois;
            using (AppMedido app = Abrir(Cenario.Variada()))
            {
                app.DefinirEdicao(true);
                app.AbrirAba("CadastroDeHorarios");
                Marcar(app, true, 2, 9);
                app.AbrirAba("Grade");
                app.Grade.AplicarBip(4, DiaDaSemana.Terca, new AlteracaoDeBip(false, null, 20, false, true));
                AppMedido.Assentar();
                app.AbrirAba("CadastroDeHorarios");
                Fotografar(app.Janela, "atrasada-cadastro-com-marcas");
                Marcar(app, false, 2, 9);

                app.AbrirAba("Grade");
                app.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(false, true, 25)));
                app.Grade.RemoverHorario(12);
                AppMedido.Assentar();
                app.AbrirAba("CadastroDeHorarios");
                Fotografar(app.Janela, "atrasada-cadastro");
                app.AbrirAba("ConfiguracaoGeral");
                Fotografar(app.Janela, "atrasada-configuracao");
                app.Grade.DesativarDia(DiaDaSemana.Terca);
                AppMedido.Assentar();
                app.AbrirAba("Grade");
                Rolar(app, 30);
                Fotografar(app.Janela, "atrasada-grade");
                depois = app.Configuracao.Atual;
            }

            using (AppMedido app = Abrir(depois))
            {
                app.DefinirEdicao(true);
                app.AbrirAba("CadastroDeHorarios");
                Fotografar(app.Janela, "atrasada-cadastro-recem-aberto");
                app.AbrirAba("ConfiguracaoGeral");
                Fotografar(app.Janela, "atrasada-configuracao-recem-aberto");
                app.AbrirAba("Grade");
                Rolar(app, 30);
                Fotografar(app.Janela, "atrasada-grade-recem-aberto");
            }

            ExigirIguais("atrasada-cadastro");
            ExigirIguais("atrasada-configuracao");
            ExigirIguais("atrasada-grade");
        }

        private static void ExigirIguais(string nome)
        {
            string recente = Path.Combine(_pasta, nome + "-recem-aberto.png");
            string resultado = Comparador.Comparar(Path.Combine(_pasta, nome + ".png"), recente, null, null);
            if (resultado != null)
            {
                throw new InvalidOperationException(nome + " difere da de um app recem-aberto: " + resultado);
            }
        }

        private static void Marcar(AppMedido app, bool marcado, params int[] horarios)
        {
            foreach (int id in horarios)
            {
                ((CheckBox)app.Achar("Marcar-" + id)).Checked = marcado;
            }
        }

        private static void FotografarDialogoDoBip(Form dialogo, string celula)
        {
            Fotografar(dialogo, "dialogo-bip-" + celula);
            CheckBox primeira = AppMedido.Todos(dialogo).OfType<CheckBox>().First();
            primeira.Checked = !primeira.Checked;
            Fotografar(dialogo, "dialogo-bip-" + celula + "-mudado");
            AppMedido.Achar(dialogo, "EscopoDias").Controls.OfType<RadioButton>().Last().Checked = true;
            Fotografar(dialogo, "dialogo-bip-" + celula + "-todos-os-dias");
            AppMedido.Achar(dialogo, "EscopoGrade").Controls.OfType<RadioButton>().Last().Checked = true;
            Fotografar(dialogo, "dialogo-bip-" + celula + "-toda-a-grade");
        }

        private static void FotografarDialogoDeHorario(Form dialogo, string nome)
        {
            Fotografar(dialogo, nome);
            if (!AppMedido.Todos(dialogo).OfType<DateTimePicker>().Any())
            {
                // Na celula travada a tela recusa com uma mensagem em vez de abrir o dialogo.
                return;
            }

            DateTimePicker inicio = AppMedido.Todos(dialogo).OfType<DateTimePicker>().First();
            DateTimePicker fim = AppMedido.Todos(dialogo).OfType<DateTimePicker>().Last();
            inicio.Value = inicio.Value.Date.AddHours(12);
            fim.Value = fim.Value.Date.AddHours(14);
            Fotografar(dialogo, nome + "-conflito");
        }

        private static void Acionar(AppMedido app, string alvo, string nome)
        {
            app.ClicarNaGrade(app.PontoDe(alvo));
            app.MoverMouse(new Point(2, 2));
            Fotografar(app.Janela, nome);
        }

        private static void Rolar(AppMedido app, int linhas)
        {
            Point centro = app.Matriz.PointToScreen(new Point(200, 200));
            for (int volta = 0; volta < Math.Abs(linhas); volta++)
            {
                Nativo.SendMessage(
                    app.Matriz.Handle, Nativo.WmMouseWheel, new IntPtr(Math.Sign(linhas) * 120 << 16), Nativo.Juntar(centro));
            }
        }

        /// <summary>O Windows nao deixa uma janela passar do tamanho do monitor; a captura precisa dela mais alta.</summary>
        private static void Dimensionar(AppMedido app, int largura, int altura)
        {
            AppMedido.Assentar();
            SemLimite escuta = new SemLimite(app.Janela);
            Nativo.SetWindowPos(app.Janela.Handle, IntPtr.Zero, 0, 0, largura, altura, 0x0014);
            escuta.ReleaseHandle();
            AppMedido.Assentar();
        }

        private static string Limpar(string texto)
        {
            return new string(texto.Normalize(System.Text.NormalizationForm.FormD)
                .Where(letra => letra < 128)
                .Select(letra => char.IsLetterOrDigit(letra) ? letra : '-')
                .ToArray()).Replace("--", "-");
        }

        private static void Fotografar(Control controle, string nome)
        {
            AppMedido.Assentar();

            // O Windows so mostra o contorno do foco se a ultima entrada foi do teclado; aqui ele aparece sempre.
            foreach (Control parte in AppMedido.Todos(controle.TopLevelControl ?? controle).Where(parte => parte.IsHandleCreated))
            {
                Nativo.SendMessage(parte.Handle, Nativo.WmUpdateUiState, new IntPtr((3 << 16) | 2), IntPtr.Zero);
            }

            controle.Refresh();
            using (Bitmap imagem = new Bitmap(controle.Width, controle.Height, PixelFormat.Format32bppRgb))
            {
                controle.DrawToBitmap(imagem, new Rectangle(Point.Empty, imagem.Size));
                PintarOAvisoPorCima(controle, imagem, nome);
                imagem.Save(Path.Combine(_pasta, nome + ".png"), ImageFormat.Png);
            }
        }

        /// <summary>DrawToBitmap pinta os filhos na ordem inversa da tela, e o aviso flutuante sumiria.</summary>
        private static void PintarOAvisoPorCima(Control controle, Bitmap imagem, string nome)
        {
            Form janela = controle as Form;
            Control aviso = janela?.Controls["ResultadoDaAcao"];
            if (aviso == null || !aviso.Visible)
            {
                return;
            }

            Point meio = new Point(aviso.Left + (aviso.Width / 2), aviso.Top + (aviso.Height / 2));
            bool porCima = ChildWindowFromPointEx(janela.Handle, meio, 1) == aviso.Handle;
            Console.WriteLine(nome + ": aviso por cima na ordem do Windows = " + porCima + ", " + aviso.Bounds + ", " + aviso.Text);
            Point canto = janela.PointToScreen(aviso.Location);
            using (Bitmap parte = new Bitmap(aviso.Width, aviso.Height))
            using (Graphics graphics = Graphics.FromImage(imagem))
            {
                aviso.DrawToBitmap(parte, new Rectangle(Point.Empty, parte.Size));
                graphics.DrawImageUnscaled(parte, canto.X - janela.Left, canto.Y - janela.Top);
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr ChildWindowFromPointEx(IntPtr pai, Point ponto, uint opcoes);

        private sealed class SemLimite : NativeWindow
        {
            public SemLimite(Form janela)
            {
                AssignHandle(janela.Handle);
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == Nativo.WmGetMinMaxInfo)
                {
                    Nativo.LimitesDaJanela limites = Marshal.PtrToStructure<Nativo.LimitesDaJanela>(m.LParam);
                    limites.TamanhoMaximo = new Point(4000, 4000);
                    Marshal.StructureToPtr(limites, m.LParam, false);
                }
            }
        }
    }
}
