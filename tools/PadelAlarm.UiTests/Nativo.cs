using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace PadelAlarm.UiTests
{
    /// <summary>So mensagens enderecadas a uma janela do app: nada aqui move o mouse ou digita no PC inteiro.</summary>
    internal static class Nativo
    {
        public const int WmClose = 0x0010;
        public const int WmKeyDown = 0x0100;
        public const int WmKeyUp = 0x0101;
        public const int WmCommand = 0x0111;
        public const int WmLButtonDown = 0x0201;
        public const int WmLButtonUp = 0x0202;
        public const int WmRButtonUp = 0x0205;

        private const int WmMouseWheel = 0x020A;
        private const int MaximoDeLinhas = 30;

        /// <summary>WM_USER + 1024: a mensagem que o NotifyIcon do WinForms recebe da bandeja.</summary>
        private const int MensagemDaBandeja = 0x0800;

        private const int EsperaMaxima = 5000;
        private const int AbortarSeTravado = 2;
        private const int ConteudoCompleto = 2;
        private const int SemMoverNemAtivar = 0x0016;

        private delegate bool AoEnumerar(IntPtr janela, IntPtr parametro);

        public static List<IntPtr> ListarJanelas(int processoId, bool soVisiveis)
        {
            List<IntPtr> janelas = new List<IntPtr>();
            EnumWindows(
                (janela, parametro) =>
                {
                    GetWindowThreadProcessId(janela, out int dono);
                    if (dono == processoId && (!soVisiveis || (IsWindowVisible(janela) && !EhDoWindows(janela))))
                    {
                        janelas.Add(janela);
                    }

                    return true;
                },
                IntPtr.Zero);
            return janelas;
        }

        public static string Descrever(IntPtr janela)
        {
            Retangulo area = ObterArea(janela);
            return ObterClasse(janela) + " \"" + ObterTitulo(janela) + "\" " + area.Esquerda + "," + area.Topo + " "
                + (area.Direita - area.Esquerda) + "x" + (area.Base - area.Topo);
        }

        /// <summary>A dica do mouse e o indicador de teclado que o Windows cria na area de trabalho isolada.</summary>
        private static bool EhDoWindows(IntPtr janela)
        {
            string classe = ObterClasse(janela);
            return classe.Contains("tooltips_class32") || classe.StartsWith("UAC");
        }

        private static string ObterClasse(IntPtr janela)
        {
            StringBuilder classe = new StringBuilder(256);
            GetClassName(janela, classe, classe.Capacity);
            return classe.ToString();
        }

        public static string ObterTitulo(IntPtr janela)
        {
            StringBuilder texto = new StringBuilder(512);
            GetWindowText(janela, texto, texto.Capacity);
            return texto.ToString();
        }

        public static void Clicar(IntPtr janela, int xDaTela, int yDaTela)
        {
            Ponto ponto = new Ponto { X = xDaTela, Y = yDaTela };
            ScreenToClient(janela, ref ponto);
            IntPtr posicao = (IntPtr)((ponto.Y << 16) | (ponto.X & 0xFFFF));
            PostMessage(janela, WmLButtonDown, (IntPtr)1, posicao);
            PostMessage(janela, WmLButtonUp, IntPtr.Zero, posicao);
        }

        public static void RolarParaOTopo(IntPtr janela)
        {
            // A grade anda uma linha por giro, qualquer que seja a forca dele.
            for (int giro = 0; giro < MaximoDeLinhas; giro++)
            {
                SendMessageTimeout(
                    janela, WmMouseWheel, (IntPtr)(120 << 16), IntPtr.Zero, AbortarSeTravado, EsperaMaxima, out _);
            }
        }

        public static void ApertarTecla(IntPtr janela, int tecla)
        {
            SendMessageTimeout(janela, WmKeyDown, (IntPtr)tecla, IntPtr.Zero, AbortarSeTravado, EsperaMaxima, out _);
            SendMessageTimeout(janela, WmKeyUp, (IntPtr)tecla, IntPtr.Zero, AbortarSeTravado, EsperaMaxima, out _);
        }

        /// <summary>Aciona o botao padrao (IDOK) de uma janela de dialogo do Windows.</summary>
        public static void Confirmar(IntPtr dialogo)
        {
            PostMessage(dialogo, WmCommand, (IntPtr)1, IntPtr.Zero);
        }

        /// <summary>Pela fila de mensagens: menus e atalhos do WinForms so enxergam a tecla por ali.</summary>
        public static void PostarTecla(IntPtr janela, int tecla)
        {
            PostMessage(janela, WmKeyDown, (IntPtr)tecla, IntPtr.Zero);
            PostMessage(janela, WmKeyUp, (IntPtr)tecla, IntPtr.Zero);
        }

        public static void FecharJanela(IntPtr janela)
        {
            PostMessage(janela, WmClose, IntPtr.Zero, IntPtr.Zero);
        }

        /// <summary>
        /// Clique no icone da bandeja, por mensagem. Vai para todas as janelas escondidas do app porque a area de
        /// trabalho isolada nao tem bandeja para dizer qual delas atende o icone; as outras ignoram.
        /// </summary>
        public static void ClicarNaBandeja(int processoId, int botao)
        {
            foreach (IntPtr janela in ListarJanelas(processoId, false).Where(janela => !IsWindowVisible(janela)
                && ObterClasse(janela).StartsWith("WindowsForms10.Window")))
            {
                PostMessage(janela, MensagemDaBandeja, IntPtr.Zero, (IntPtr)botao);
            }
        }

        /// <summary>Janela escondida que atende o icone da bandeja, ou zero se o Windows nao conhece o icone.</summary>
        public static IntPtr LocalizarBandeja(int processoId)
        {
            foreach (IntPtr janela in ListarJanelas(processoId, false))
            {
                for (int numero = 1; numero <= 3; numero++)
                {
                    IdentificadorDeIcone icone = new IdentificadorDeIcone { Janela = janela, Numero = numero };
                    icone.Tamanho = Marshal.SizeOf(icone);
                    if (Shell_NotifyIconGetRect(ref icone, out _) >= 0)
                    {
                        return janela;
                    }
                }
            }

            return IntPtr.Zero;
        }

        public static void Redimensionar(IntPtr janela, int largura, int altura)
        {
            SetWindowPos(janela, IntPtr.Zero, 0, 0, largura, altura, SemMoverNemAtivar);
        }

        public static Retangulo ObterArea(IntPtr janela)
        {
            GetWindowRect(janela, out Retangulo area);
            return area;
        }

        public static bool Imprimir(IntPtr janela, IntPtr contexto)
        {
            return PrintWindow(janela, contexto, ConteudoCompleto);
        }

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(AoEnumerar aoEnumerar, IntPtr parametro);

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr janela, out int processoId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr janela);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr janela, StringBuilder texto, int tamanho);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr janela, StringBuilder classe, int tamanho);

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr janela, ref Ponto ponto);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr janela, int mensagem, IntPtr primeiro, IntPtr segundo);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessageTimeout(
            IntPtr janela, int mensagem, IntPtr primeiro, IntPtr segundo, int opcoes, int espera, out IntPtr resultado);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr janela, IntPtr depoisDe, int x, int y, int largura, int altura, int opcoes);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr janela, out Retangulo area);

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr janela, IntPtr contexto, int opcoes);

        [DllImport("shell32.dll")]
        private static extern int Shell_NotifyIconGetRect(ref IdentificadorDeIcone icone, out Retangulo area);

        [StructLayout(LayoutKind.Sequential)]
        internal struct Retangulo
        {
            public int Esquerda;
            public int Topo;
            public int Direita;
            public int Base;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Ponto
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IdentificadorDeIcone
        {
            public int Tamanho;
            public IntPtr Janela;
            public int Numero;
            public Guid Guid;
        }
    }
}
