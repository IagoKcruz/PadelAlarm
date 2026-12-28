using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace PadelAlarm.UiTests
{
    /// <summary>Um PadelAlarm aberto pelo teste. O Dispose encerra so este processo, pelo PID.</summary>
    internal sealed class AppAberto : IDisposable
    {
        /// <summary>
        /// Toggle, Invoke e Select mudam o app na hora, mas so devolvem a chamada cerca de 2 segundos depois. Comecar
        /// outra antes disso a deixa presa na fila.
        /// </summary>
        private const int EsperaDaAcao = 3000;

        /// <summary>Ficam no cabecalho, sempre visiveis: guardar evita varrer a grade inteira a cada consulta.</summary>
        private static readonly string[] Fixos =
        {
            "ModoEdicao", "EstadoDosBips", "PausarOuRetomarOsBips", "Matriz",
            "Grade", "CadastroDeHorarios", "ConfiguracaoGeral", "RegistroDeBips", "Regras"
        };

        private readonly PastaDeTeste _pasta;
        private readonly Process _processo;
        private readonly Dictionary<string, AutomationElement> _fixos = new Dictionary<string, AutomationElement>();
        private IntPtr _principal;

        public AppAberto(PastaDeTeste pasta)
        {
            _pasta = pasta;
            _processo = Process.Start(
                new ProcessStartInfo(pasta.Executavel) { UseShellExecute = false, WorkingDirectory = pasta.Caminho });
            GrupoDeProcessos.Incluir(_processo);
            Console.WriteLine("PID     " + _processo.Id + "  " + pasta.Executavel);
            Abriu = Espera.Ate(() => Janela != IntPtr.Zero && Existe("ModoEdicao"), 15000);
            if (Abriu)
            {
                // A grade abre no horario atual; os cliques por coordenada dos roteiros contam com o topo a vista.
                System.Threading.Thread.Sleep(500);
                Nativo.RolarParaOTopo(ObterJanelaDe(Esperar("Matriz")));
            }
        }

        public bool Abriu { get; }

        public int Id
        {
            get { return _processo.Id; }
        }

        public bool Encerrou
        {
            get { return _processo.HasExited; }
        }

        /// <summary>Janela principal visivel, ou zero.</summary>
        public IntPtr Janela
        {
            get
            {
                if (_principal == IntPtr.Zero)
                {
                    _principal = Janelas.FirstOrDefault(janela =>
                        Nativo.ObterTitulo(janela) == "PadelAlarm" && Localizar("ModoEdicao", janela) != null);
                }

                return Janelas.Contains(_principal) ? _principal : IntPtr.Zero;
            }
        }

        public List<IntPtr> Janelas
        {
            get { return Nativo.ListarJanelas(_processo.Id, true); }
        }

        public bool EsperarEncerrar(int limite)
        {
            return _processo.WaitForExit(limite);
        }

        public AutomationElement Procurar(string id)
        {
            if (_fixos.TryGetValue(id, out AutomationElement fixo))
            {
                return Janela == IntPtr.Zero ? null : fixo;
            }

            AutomationElement achado = EhDaMatriz(id)
                ? Esperar("Matriz").FindFirst(
                    TreeScope.Children, new PropertyCondition(AutomationElement.AutomationIdProperty, id))
                : Janelas.Select(janela => Localizar(id, janela)).FirstOrDefault(elemento => elemento != null);
            if (achado != null && Fixos.Contains(id))
            {
                _fixos[id] = achado;
            }

            return achado;
        }

        private static bool EhDaMatriz(string id)
        {
            return new[] { "Segunda-", "Terca-", "Quarta-", "Quinta-", "Sexta-", "Sabado-", "Domingo-" }.Any(id.StartsWith);
        }

        /// <summary>Quantos elementos da janela principal, de qualquer tipo, usam o mesmo id.</summary>
        public int Contar(string id)
        {
            return AutomationElement.FromHandle(Janela).FindAll(
                TreeScope.Subtree, new PropertyCondition(AutomationElement.AutomationIdProperty, id)).Count;
        }

        public AutomationElement ProcurarPorNome(string nome, ControlType tipo = null)
        {
            Condition condicao = new PropertyCondition(AutomationElement.NameProperty, nome);
            if (tipo != null)
            {
                condicao = new AndCondition(
                    condicao, new PropertyCondition(AutomationElement.ControlTypeProperty, tipo));
            }

            return Janelas
                .Select(janela => AutomationElement.FromHandle(janela).FindFirst(TreeScope.Subtree, condicao))
                .FirstOrDefault(elemento => elemento != null);
        }

        public AutomationElement ProcurarPorTrecho(string trecho)
        {
            return AutomationElement.FromHandle(Janela)
                .FindAll(TreeScope.Subtree, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
                .Cast<AutomationElement>()
                .FirstOrDefault(elemento => elemento.Current.Name.Contains(trecho));
        }

        public bool Existe(string id)
        {
            return Procurar(id) != null;
        }

        public AutomationElement Esperar(string id)
        {
            AutomationElement elemento = null;
            if (!Espera.Ate(() => (elemento = Procurar(id)) != null))
            {
                throw new InvalidOperationException("Elemento nao encontrado: " + id);
            }

            return elemento;
        }

        public string Nome(string id)
        {
            return Procurar(id)?.Current.Name;
        }

        public ToggleState Estado(string id)
        {
            return ((TogglePattern)Esperar(id).GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState;
        }

        /// <summary>Invoke, Toggle ou Select, o que o elemento oferecer.</summary>
        public void Acionar(string id)
        {
            Acionar(Esperar(id));
        }

        public void Acionar(AutomationElement elemento)
        {
            // Fora desta thread: quem abre um dialogo modal so devolve a chamada quando ele fecha.
            Task acao = Task.Run(() =>
            {
                if (elemento.TryGetCurrentPattern(TogglePattern.Pattern, out object alternar))
                {
                    ((TogglePattern)alternar).Toggle();
                }
                else if (elemento.TryGetCurrentPattern(InvokePattern.Pattern, out object invocar))
                {
                    ((InvokePattern)invocar).Invoke();
                }
                else
                {
                    ((SelectionItemPattern)elemento.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                }
            });
            try
            {
                acao.Wait(EsperaDaAcao);
            }
            catch (AggregateException falha) when (falha.InnerException is ElementNotEnabledException)
            {
                Console.WriteLine("NOTA    elemento desabilitado: " + elemento.Current.Name);
            }
        }

        /// <summary>Clique por mensagem na janela do proprio elemento, no centro dele.</summary>
        public void Clicar(string id)
        {
            Clicar(Esperar(id));
        }

        public void Clicar(AutomationElement elemento)
        {
            System.Windows.Rect area = elemento.Current.BoundingRectangle;
            Nativo.Clicar(
                ObterJanelaDe(elemento), (int)(area.X + (area.Width / 2)), (int)(area.Y + (area.Height / 2)));
        }

        /// <summary>
        /// Item do menu da celula ou da bandeja. Por mensagem, e nao por Invoke: o Invoke so volta quando o dialogo
        /// aberto pelo item fecha, e ate la o UI Automation inteiro fica preso.
        /// </summary>
        public bool EscolherNoMenu(string nome)
        {
            AutomationElement item = null;
            if (!Espera.Ate(() => (item = ProcurarPorNome(nome, ControlType.MenuItem)) != null))
            {
                return false;
            }

            Clicar(item);
            return true;
        }

        public void ApertarEsc(AutomationElement itemDeMenu)
        {
            Nativo.PostarTecla(ObterJanelaDe(itemDeMenu), Tecla.Esc);
        }

        public bool FecharMenu()
        {
            AutomationElement item = ProcurarPorNome("Voltar ao molde", ControlType.MenuItem);
            if (item != null)
            {
                ApertarEsc(item);
            }

            return Espera.Ate(() => ProcurarPorNome("Voltar ao molde", ControlType.MenuItem) == null);
        }

        public void AbrirMenuDaCelula(string dia, int horario, string item)
        {
            Acionar(dia + "-" + horario + "-Menu");
            if (!EscolherNoMenu(item))
            {
                throw new InvalidOperationException("O menu nao abriu em " + dia + " " + horario);
            }
        }

        public void LigarEdicao()
        {
            if (Estado("ModoEdicao") == ToggleState.Off)
            {
                Clicar("ModoEdicao");
                Espera.Ate(() => Estado("ModoEdicao") == ToggleState.On);
            }
        }

        public void DesligarEdicao()
        {
            Clicar("ModoEdicao");
            Espera.Ate(() => Estado("ModoEdicao") == ToggleState.Off);
        }

        public void AbrirAba(string id)
        {
            SelectionItemPattern aba =
                (SelectionItemPattern)Esperar(id).GetCurrentPattern(SelectionItemPattern.Pattern);
            Clicar(id);
            if (!Espera.Ate(() => aba.Current.IsSelected))
            {
                throw new InvalidOperationException("A aba nao abriu: " + id);
            }
        }

        /// <summary>Pelo menu da bandeja, com a confirmacao.</summary>
        public bool Desligar()
        {
            bool menu = AbrirMenuDaBandeja("Desligar programa");
            string pergunta = menu ? FecharMensagem("DesligarPrograma") : null;
            bool encerrou = pergunta != null && EsperarEncerrar(8000);
            if (!encerrou)
            {
                Console.WriteLine("NOTA    menu da bandeja: " + menu + ", pergunta: " + pergunta + ", janelas: "
                    + string.Join(" | ", Janelas.Select(Nativo.Descrever)));
            }

            return encerrou;
        }

        public bool AbrirMenuDaBandeja(string item)
        {
            Nativo.ClicarNaBandeja(Id, Nativo.WmRButtonUp);
            if (EscolherNoMenu(item))
            {
                return true;
            }

            // O clique simulado nao tira o foco da janela do app, como um clique na bandeja tiraria, e as vezes o menu
            // fecha sozinho na primeira vez.
            Console.WriteLine("NOTA    o menu da bandeja nao ficou aberto; segunda tentativa");
            Nativo.ClicarNaBandeja(Id, Nativo.WmRButtonUp);
            return EscolherNoMenu(item);
        }

        public void Apertar(string id, int tecla, int vezes = 1)
        {
            IntPtr janela = ObterJanelaDe(Esperar(id));
            for (int vez = 0; vez < vezes; vez++)
            {
                Nativo.ApertarTecla(janela, tecla);
            }
        }

        /// <summary>Muda a hora de um campo HH:mm pelas setas, depois de clicar na parte das horas.</summary>
        public void MudarHora(string id, int tecla)
        {
            AutomationElement campo = Esperar(id);
            System.Windows.Rect area = campo.Current.BoundingRectangle;
            IntPtr janela = ObterJanelaDe(campo);
            Nativo.Clicar(janela, (int)area.X + 12, (int)(area.Y + (area.Height / 2)));
            System.Threading.Thread.Sleep(150);
            Nativo.ApertarTecla(janela, tecla);
        }

        public void DefinirNumero(string id, int valor)
        {
            ((RangeValuePattern)Esperar(id).GetCurrentPattern(RangeValuePattern.Pattern)).SetValue(valor);
        }

        public bool NumeroTravado(string id)
        {
            return ((RangeValuePattern)Esperar(id).GetCurrentPattern(RangeValuePattern.Pattern)).Current.IsReadOnly;
        }

        public double LerNumero(string id)
        {
            return ((RangeValuePattern)Esperar(id).GetCurrentPattern(RangeValuePattern.Pattern)).Current.Value;
        }

        public bool EsperarSumir(string id)
        {
            return Espera.Ate(() => !Existe(id));
        }

        /// <summary>Texto da mensagem aberta, depois de fecha-la pelo botao pedido; null se nenhuma abriu.</summary>
        public string FecharMensagem(string botao = "OK", string captura = null)
        {
            if (!Espera.Ate(() => Existe("TextoDaMensagem")))
            {
                return null;
            }

            string texto = Nome("TextoDaMensagem");
            if (captura != null)
            {
                CapturarDialogo("TextoDaMensagem", captura);
            }

            Acionar(botao);
            EsperarSumir("TextoDaMensagem");
            return texto;
        }

        public void Capturar(string nome)
        {
            Capturar(Janela, nome);
        }

        /// <summary>Captura a janela de topo que contem o elemento.</summary>
        public void CapturarDialogo(string idDentroDele, string nome)
        {
            Capturar(Janelas.First(janela => Localizar(idDentroDele, janela) != null), nome);
        }

        public void CapturarDono(AutomationElement elemento, string nome)
        {
            Capturar(ObterJanelaDe(elemento), nome);
        }

        public void Capturar(IntPtr janela, string nome)
        {
            Nativo.Retangulo area = Nativo.ObterArea(janela);
            using (Bitmap imagem = new Bitmap(area.Direita - area.Esquerda, area.Base - area.Topo))
            {
                using (Graphics graphics = Graphics.FromImage(imagem))
                {
                    IntPtr contexto = graphics.GetHdc();
                    Nativo.Imprimir(janela, contexto);
                    graphics.ReleaseHdc(contexto);
                }

                imagem.Save(Path.Combine(_pasta.Capturas, nome + ".png"), ImageFormat.Png);
            }
        }

        public void Dispose()
        {
            if (!_processo.HasExited)
            {
                Console.WriteLine("NOTA    encerrado a forca pelo PID " + _processo.Id);
                _processo.Kill();
                _processo.WaitForExit(5000);
            }

            _processo.Dispose();
        }

        private static AutomationElement Localizar(string id, IntPtr janela)
        {
            try
            {
                // Sem os paineis: a aba Regras tem um cartao com o mesmo id do botao "ModoEdicao".
                return AutomationElement.FromHandle(janela).FindFirst(TreeScope.Subtree, new AndCondition(
                    new PropertyCondition(AutomationElement.AutomationIdProperty, id),
                    new NotCondition(
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Pane))));
            }
            catch (ElementNotAvailableException)
            {
                return null;
            }
        }

        private static IntPtr ObterJanelaDe(AutomationElement elemento)
        {
            AutomationElement atual = elemento;
            while (atual.Current.NativeWindowHandle == 0)
            {
                atual = TreeWalker.RawViewWalker.GetParent(atual);
            }

            return (IntPtr)atual.Current.NativeWindowHandle;
        }
    }
}
