using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;

namespace PadelAlarm.Medidor
{
    internal static class Nativo
    {
        public const int WmPaint = 0x000F;
        public const int WmGetMinMaxInfo = 0x0024;
        public const int WmUpdateUiState = 0x0128;
        public const int WmMouseMove = 0x0200;
        public const int WmLButtonDown = 0x0201;
        public const int WmLButtonUp = 0x0202;
        public const int WmMouseWheel = 0x020A;
        public const int WmMouseLeave = 0x02A3;

        private const uint AcessoTotal = 0x000F01FF;

        private delegate bool AoEnumerar(IntPtr janela, IntPtr dado);

        public static IntPtr Juntar(Point ponto)
        {
            return new IntPtr((ponto.Y << 16) | (ponto.X & 0xFFFF));
        }

        public static int ContarObjetos(bool gdi)
        {
            return GetGuiResources(GetCurrentProcess(), gdi ? 0 : 1);
        }

        public static int ContarJanelasFilhas(IntPtr janela)
        {
            int total = 0;
            EnumChildWindows(janela, (filha, dado) => ++total > 0, IntPtr.Zero);
            return total;
        }

        /// <summary>
        /// Roda o comando em uma area de trabalho do Windows que ninguem ve e devolve o codigo de saida. Assim nenhuma
        /// janela aparece e o foco de quem esta usando o PC nao e roubado.
        /// </summary>
        public static int ExecutarEscondido(string comando)
        {
            string nome = "PadelAlarmMedidor" + System.Diagnostics.Process.GetCurrentProcess().Id;
            IntPtr area = CreateDesktop(nome, IntPtr.Zero, IntPtr.Zero, 0, AcessoTotal, IntPtr.Zero);
            if (area == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            try
            {
                Abertura abertura = new Abertura
                {
                    AreaDeTrabalho = nome,
                    Opcoes = 0x0100,
                    Entrada = GetStdHandle(-10),
                    Saida = GetStdHandle(-11),
                    Erro = GetStdHandle(-12)
                };
                abertura.Tamanho = Marshal.SizeOf(abertura);
                if (!CreateProcess(null, comando, IntPtr.Zero, IntPtr.Zero, true, 0, IntPtr.Zero, null, ref abertura, out Processo processo))
                {
                    throw new Win32Exception();
                }

                WaitForSingleObject(processo.Identificador, 0xFFFFFFFF);
                GetExitCodeProcess(processo.Identificador, out int codigo);
                CloseHandle(processo.Thread);
                CloseHandle(processo.Identificador);
                return codigo;
            }
            finally
            {
                CloseDesktop(area);
            }
        }

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr janela, int mensagem, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(Point ponto);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr janela, System.Text.StringBuilder nome, int tamanho);

        /// <summary>Nome da area de trabalho em que este processo desenha: "Default" e a que o usuario ve.</summary>
        public static string ObterAreaDeTrabalho()
        {
            System.Text.StringBuilder nome = new System.Text.StringBuilder(256);
            GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, nome, nome.Capacity * 2, out int _);
            return nome.ToString();
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDesktop(int thread);

        [DllImport("kernel32.dll")]
        private static extern int GetCurrentThreadId();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetUserObjectInformation(
            IntPtr objeto, int indice, System.Text.StringBuilder texto, int tamanho, out int necessario);

        [DllImport("user32.dll")]
        public static extern bool GetUpdateRect(IntPtr janela, out Retangulo area, bool apagar);

        [DllImport("user32.dll")]
        public static extern int GetUpdateRgn(IntPtr janela, IntPtr regiao, bool apagar);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateRectRgn(int esquerda, int topo, int direita, int baixo);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr objeto);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr janela, IntPtr depois, int x, int y, int largura, int altura, uint opcoes);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr janela, AoEnumerar retorno, IntPtr dado);

        [DllImport("user32.dll")]
        private static extern int GetGuiResources(IntPtr processo, int tipo);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateDesktop(
            string nome, IntPtr dispositivo, IntPtr modo, int opcoes, uint acesso, IntPtr seguranca);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr area);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetStdHandle(int qual);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcess(
            string aplicativo, string comando, IntPtr segurancaDoProcesso, IntPtr segurancaDaThread, bool herdarSaidas,
            int opcoes, IntPtr ambiente, string pasta, ref Abertura abertura, out Processo processo);

        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(IntPtr identificador, uint limite);

        [DllImport("kernel32.dll")]
        private static extern bool GetExitCodeProcess(IntPtr identificador, out int codigo);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr identificador);

        [StructLayout(LayoutKind.Sequential)]
        internal struct Retangulo
        {
            public int Esquerda;
            public int Topo;
            public int Direita;
            public int Base;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct LimitesDaJanela
        {
            public Point Reservado;
            public Point TamanhoMaximizado;
            public Point PosicaoMaximizada;
            public Point TamanhoMinimo;
            public Point TamanhoMaximo;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Abertura
        {
            public int Tamanho;
            public string Reservado;
            public string AreaDeTrabalho;
            public string Titulo;
            public int X;
            public int Y;
            public int Largura;
            public int Altura;
            public int Colunas;
            public int Linhas;
            public int Cor;
            public int Opcoes;
            public short Exibicao;
            public short TamanhoReservado;
            public IntPtr Reservado2;
            public IntPtr Entrada;
            public IntPtr Saida;
            public IntPtr Erro;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Processo
        {
            public IntPtr Identificador;
            public IntPtr Thread;
            public int Id;
            public int ThreadId;
        }
    }
}
