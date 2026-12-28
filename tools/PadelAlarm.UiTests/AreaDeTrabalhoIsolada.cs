using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace PadelAlarm.UiTests
{
    /// <summary>
    /// Roda o teste em outra area de trabalho do Windows, que ninguem ve. O PC fica em uso durante o teste: la o app
    /// nao rouba o foco de ninguem, e ninguem clica no app de teste sem querer. So nao existe bandeja nela.
    /// </summary>
    internal static class AreaDeTrabalhoIsolada
    {
        // Uma por teste: dois apps na mesma area se cobrem, e clique em janela coberta nao conta.
        private static readonly string Nome = "PadelAlarmTestes" + System.Diagnostics.Process.GetCurrentProcess().Id;

        private const uint AcessoTotal = 0x000F01FF;
        private const int UsarSaidas = 0x0100;
        private const uint SemLimite = 0xFFFFFFFF;

        /// <summary>Roda o comando na outra area e devolve o codigo de saida dele.</summary>
        public static int Executar(string comando)
        {
            IntPtr area = CreateDesktop(Nome, IntPtr.Zero, IntPtr.Zero, 0, AcessoTotal, IntPtr.Zero);
            if (area == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            try
            {
                Abertura abertura = new Abertura
                {
                    AreaDeTrabalho = Nome,
                    Opcoes = UsarSaidas,
                    Entrada = GetStdHandle(-10),
                    Saida = GetStdHandle(-11),
                    Erro = GetStdHandle(-12)
                };
                abertura.Tamanho = Marshal.SizeOf(abertura);
                if (!CreateProcess(
                    null, comando, IntPtr.Zero, IntPtr.Zero, true, 0, IntPtr.Zero, null, ref abertura, out Processo processo))
                {
                    throw new Win32Exception();
                }

                WaitForSingleObject(processo.Identificador, SemLimite);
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

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateDesktop(
            string nome, IntPtr dispositivo, IntPtr modo, int opcoes, uint acesso, IntPtr seguranca);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr area);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetStdHandle(int qual);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcess(
            string aplicativo,
            string comando,
            IntPtr segurancaDoProcesso,
            IntPtr segurancaDaThread,
            bool herdarSaidas,
            int opcoes,
            IntPtr ambiente,
            string pasta,
            ref Abertura abertura,
            out Processo processo);

        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(IntPtr identificador, uint limite);

        [DllImport("kernel32.dll")]
        private static extern bool GetExitCodeProcess(IntPtr identificador, out int codigo);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr identificador);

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
