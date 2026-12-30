using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Medidor
{
    /// <summary>
    /// O app inteiro montado pela injecao de dependencia dele, com relogio parado e sem audio nem agendador. Acha as
    /// partes por Name e pelo nome de acessibilidade, que a v3 tem de manter por causa dos roteiros do qa-app.
    /// </summary>
    internal sealed class AppMedido : IDisposable
    {
        public const string PastaFixa = @"C:\PadelAlarm";

        private readonly ServiceProvider _provider;
        private readonly IDisposable _aplicativo;

        /// <param name="pastaReal">Null para configuracao so em memoria. Com pasta, grava o config.json de verdade nela.</param>
        public AppMedido(ConfiguracaoDoApp inicial, bool mensagensReais, string pastaReal = null, string[] log = null)
        {
            Relogio = new RelogioParado { Agora = Cenario.Agora };
            Assembly desktop = Assembly.Load("PadelAlarm.Desktop");
            ServiceCollection services = new ServiceCollection();
            Registrar(desktop, services, pastaReal ?? PastaFixa);
            services.AddSingleton<IRelogio>(Relogio);
            Trocar(services, typeof(IAgendador), new Dictionary<string, Func<object[], object>>
            {
                ["get_Pausado"] = argumentos => Pausado,
                ["Pausar"] = argumentos => Pausado = true,
                ["Retomar"] = argumentos => Pausado = false
            });
            Trocar(services, typeof(IAudioService), new Dictionary<string, Func<object[], object>>
            {
                ["ListarSons"] = argumentos => new[] { "bip-duplo.wav", "bip-simples.wav" },
                ["DefinirVolumeDaMusica"] = argumentos => true,
                ["ListarDispositivos"] = argumentos => new[]
                {
                    new DispositivoDeSaida("monitor", "Alto-falantes (Bematech)", true),
                    new DispositivoDeSaida("usb", "Adaptador USB", false)
                }
            });
            Trocar(services, typeof(ICadastroDeSons));
            Trocar(services, typeof(IRegistroDeBips), new Dictionary<string, Func<object[], object>>
            {
                ["LerDia"] = argumentos => log ?? new string[0]
            });
            if (!mensagensReais)
            {
                Trocar(services, desktop.GetTypes().Single(tipo => tipo.Name == "IMensageiro"), new Dictionary<string, Func<object[], object>>
                {
                    ["Confirmar"] = argumentos => true,
                    ["Informar"] = argumentos => throw new InvalidOperationException("Mensagem inesperada: " + argumentos[0])
                });
            }

            if (pastaReal == null)
            {
                ConfiguracaoDoApp gravada = inicial;
                Trocar(services, typeof(IConfiguracaoRepository), new Dictionary<string, Func<object[], object>>
                {
                    ["Carregar"] = argumentos => gravada,
                    ["Salvar"] = argumentos => gravada = (ConfiguracaoDoApp)argumentos[0]
                });
            }

            _provider = services.BuildServiceProvider();
            if (pastaReal != null)
            {
                _provider.GetRequiredService<IConfiguracaoRepository>().Salvar(inicial);
            }

            Type tipoDoAplicativo = desktop.GetTypes().Single(tipo => tipo.Name == "AplicativoNaBandeja");
            _aplicativo = (IDisposable)ActivatorUtilities.CreateInstance(_provider, tipoDoAplicativo, (Action)(() => { }));
            Chamar(_aplicativo, "Iniciar");
            Janela = Application.OpenForms.Cast<Form>().Last();
            Contador = new Contador(Janela, Matriz);
        }

        public bool Pausado { get; private set; }

        public RelogioParado Relogio { get; }

        public Form Janela { get; }

        public Contador Contador { get; }

        public IGradeService Grade
        {
            get { return _provider.GetRequiredService<IGradeService>(); }
        }

        public IConfiguracaoService Configuracao
        {
            get { return _provider.GetRequiredService<IConfiguracaoService>(); }
        }

        public object Aplicativo
        {
            get { return _aplicativo; }
        }

        public Control Matriz
        {
            get { return Achar("Matriz"); }
        }

        /// <summary>A tela da aba Grade, que contem a matriz.</summary>
        public Control TelaDaGrade
        {
            get
            {
                Control tela = Matriz;
                while (!(tela is UserControl) && tela.Parent != null && !(tela.Parent is Form))
                {
                    tela = tela.Parent;
                }

                return tela;
            }
        }

        public static void Assentar()
        {
            // Duas vezes: o primeiro lote pode ter agendado trabalho com BeginInvoke.
            Application.DoEvents();
            Application.DoEvents();
        }

        public static void Chamar(object alvo, string metodo)
        {
            alvo.GetType()
                .GetMethod(metodo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null)
                .Invoke(alvo, null);
        }

        public static IEnumerable<Control> Todos(Control raiz)
        {
            return new[] { raiz }.Concat(raiz.Controls.Cast<Control>().SelectMany(Todos));
        }

        public static Control Achar(Control raiz, string nome)
        {
            return Todos(raiz).FirstOrDefault(controle => controle.Name == nome)
                ?? throw new InvalidOperationException("Nao achei o controle " + nome);
        }

        public static void Clicar(Control botao)
        {
            ((Button)botao).PerformClick();
        }

        public Control Achar(string nome)
        {
            return Achar(Janela, nome);
        }

        public void AbrirAba(string nome)
        {
            Clicar(Achar(nome));
            Assentar();
            Contador.Incluir(Janela);
        }

        public void DefinirEdicao(bool ligada)
        {
            Control botao = Achar("ModoEdicao");
            bool atual = botao.Text.StartsWith("Desligar", StringComparison.Ordinal);
            if (atual != ligada)
            {
                Clicar(botao);
                Assentar();
            }
        }

        /// <summary>Ex.: "Terça 06:00-07:15, bip final".</summary>
        public Point PontoDe(string nomeDoAlvo)
        {
            AccessibleObject raiz = Matriz.AccessibilityObject;
            for (int indice = 0; indice < raiz.GetChildCount(); indice++)
            {
                AccessibleObject filho = raiz.GetChild(indice);
                if (filho.Name == nomeDoAlvo)
                {
                    Rectangle area = Matriz.RectangleToClient(filho.Bounds);
                    return new Point(area.X + (area.Width / 2), area.Y + (area.Height / 2));
                }
            }

            throw new InvalidOperationException("Nao achei na grade: " + nomeDoAlvo);
        }

        public void ClicarNaGrade(Point ponto)
        {
            IntPtr posicao = Nativo.Juntar(ponto);

            // O WinForms descarta o clique se houver outra janela por cima, como a dica do mouse.
            IntPtr porCima = Nativo.WindowFromPoint(Matriz.PointToScreen(ponto));
            if (porCima != Matriz.Handle)
            {
                System.Text.StringBuilder classe = new System.Text.StringBuilder(200);
                Nativo.GetClassName(porCima, classe, classe.Capacity);
                throw new InvalidOperationException("Clique coberto por outra janela: " + classe);
            }

            Nativo.SendMessage(Matriz.Handle, Nativo.WmLButtonDown, new IntPtr(1), posicao);
            Nativo.SendMessage(Matriz.Handle, Nativo.WmLButtonUp, IntPtr.Zero, posicao);
        }

        public void MoverMouse(Point ponto)
        {
            Nativo.SendMessage(Matriz.Handle, Nativo.WmMouseMove, IntPtr.Zero, Nativo.Juntar(ponto));
        }

        /// <summary>Tira o mouse da grade, mesmo com ele segurado nela.</summary>
        public void TirarMouse()
        {
            bool segurado = Contador.SegurarMouse;
            Contador.SegurarMouse = false;
            Nativo.SendMessage(Matriz.Handle, Nativo.WmMouseLeave, IntPtr.Zero, IntPtr.Zero);
            Contador.SegurarMouse = segurado;
        }

        /// <summary>Menu guardado em um campo do objeto, o unico jeito de chegar nele: menu nao e filho da janela.</summary>
        public static ContextMenuStrip AcharMenu(object dono)
        {
            for (Type tipo = dono.GetType(); tipo != null; tipo = tipo.BaseType)
            {
                foreach (FieldInfo campo in tipo.GetFields(
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                {
                    if (campo.GetValue(dono) is ContextMenuStrip menu)
                    {
                        return menu;
                    }
                }
            }

            throw new InvalidOperationException("Nao achei o menu de " + dono.GetType().Name);
        }

        public static ToolStripItem AcharItem(ContextMenuStrip menu, string nome)
        {
            return menu.Items.Cast<ToolStripItem>().FirstOrDefault(item => item.AccessibleName == nome || item.Text == nome)
                ?? throw new InvalidOperationException("Nao achei no menu: " + nome + ". Itens: " + string.Join(" / ", menu.Items.Cast<ToolStripItem>().Select(item => item.Text)));
        }

        /// <summary>
        /// Executa uma acao que abre uma janela modal e chama a outra quando ela aparecer. A janela e fechada no fim, se a
        /// propria acao nao tiver fechado.
        /// </summary>
        public static void ComJanelaModal(Action abrir, Action<Form> dentro)
        {
            List<Form> antes = Application.OpenForms.Cast<Form>().ToList();
            Exception falha = null;
            bool apareceu = false;
            using (Timer timer = new Timer { Interval = 30 })
            {
                timer.Tick += (remetente, argumentos) =>
                {
                    Form nova = Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Visible && !antes.Contains(form));
                    if (nova == null)
                    {
                        return;
                    }

                    timer.Stop();
                    apareceu = true;
                    try
                    {
                        Assentar();
                        dentro(nova);
                    }
                    catch (Exception excecao)
                    {
                        falha = excecao;
                    }

                    if (nova.Visible)
                    {
                        nova.Close();
                    }
                };
                timer.Start();
                abrir();
            }

            if (falha != null)
            {
                throw new InvalidOperationException("Falhou dentro da janela modal: " + falha.Message, falha);
            }

            if (!apareceu)
            {
                throw new InvalidOperationException("A janela modal nao apareceu.");
            }
        }

        public void Dispose()
        {
            _aplicativo.Dispose();
            _provider.Dispose();
        }

        private static void Registrar(Assembly desktop, ServiceCollection services, string pasta)
        {
            MethodInfo registrar = desktop.GetTypes().Single(tipo => tipo.Name == "ConfiguradorDeServicos")
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .First(metodo => metodo.Name == "Registrar");
            registrar.Invoke(null, registrar.GetParameters().Select(parametro => ObterArgumento(parametro, services, pasta)).ToArray());
        }

        private static object ObterArgumento(ParameterInfo parametro, ServiceCollection services, string pasta)
        {
            if (parametro.ParameterType.IsInstanceOfType(services))
            {
                return services;
            }

            if (parametro.ParameterType == typeof(string))
            {
                return pasta;
            }

            if (parametro.ParameterType == typeof(CaminhosDoApp))
            {
                return new CaminhosDoApp(pasta);
            }

            return parametro.HasDefaultValue ? parametro.DefaultValue : null;
        }

        private static void Trocar(ServiceCollection services, Type tipo, Dictionary<string, Func<object[], object>> respostas = null)
        {
            services.AddSingleton(tipo, Duble.Criar(tipo, respostas));
        }

        /// <summary>Classe comum, e nao Duble: e lido uma vez por celula, e o custo do proxy entraria na medida.</summary>
        internal sealed class RelogioParado : IRelogio
        {
            public DateTime Agora { get; set; }
        }
    }
}
