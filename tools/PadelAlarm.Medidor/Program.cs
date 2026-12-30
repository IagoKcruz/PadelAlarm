using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace PadelAlarm.Medidor
{
    internal static class Program
    {
        private const string Interno = "--dentro";
        private const int AberturasFrias = 6;

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                if (args.Length == 0)
                {
                    Console.WriteLine("tempos [saida.csv] | decompor <saida.csv> | capturas <pasta> | repintura <pasta das diferencas> | comparar <pasta antes> <pasta depois> [pasta das diferencas]");
                    return 2;
                }

                if (args[0] == "comparar")
                {
                    return Comparador.Executar(args[1], args[2], args.Length > 3 ? args[3] : null);
                }

                if (args[0] != Interno)
                {
                    return Escondido(args);
                }

                if (!Nativo.ObterAreaDeTrabalho().StartsWith("PadelAlarmMedidor", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("So roda na area de trabalho escondida: use tempos ou capturas.");
                }

                CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
                CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
                Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // Erro dentro de um evento tem de derrubar o medidor, e nao abrir a caixa de erro do WinForms.
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                switch (args[1])
                {
                    case "fria":
                        File.WriteAllText(args[2], Medicoes.AberturaFria().ToString("R", CultureInfo.InvariantCulture));
                        return 0;
                    case "tempos":
                        File.WriteAllLines(
                            args[2],
                            Medicoes.Executar(args.Skip(3).Select(valor => double.Parse(valor, CultureInfo.InvariantCulture)).ToList()),
                            new UTF8Encoding(true));
                        return 0;
                    case "decompor":
                        File.WriteAllLines(args[2], Decomposicao.Executar(), new UTF8Encoding(true));
                        return 0;
                    case "repintura":
                        return Repintura.Executar(args[2]);
                    default:
                        Capturas.Executar(args[2]);
                        return 0;
                }
            }
            catch (Exception falha)
            {
                Console.Error.WriteLine(falha);
                return 1;
            }
        }

        private static int Escondido(string[] args)
        {
            if (args[0] == "capturas" || args[0] == "repintura")
            {
                return Rodar(args[0], Path.GetFullPath(args[1]));
            }

            if (args[0] == "decompor")
            {
                string destino = Path.GetFullPath(args[1]);
                int codigoDaDecomposicao = Rodar("decompor", destino);
                Console.OutputEncoding = Encoding.UTF8;
                Console.WriteLine(codigoDaDecomposicao == 0 ? File.ReadAllText(destino) : "falhou");
                return codigoDaDecomposicao;
            }

            if (args[0] != "tempos")
            {
                throw new ArgumentException("Modo desconhecido: " + args[0]);
            }

            string temporario = Path.GetTempFileName();
            List<string> frias = new List<string>();
            for (int volta = 0; volta <= AberturasFrias; volta++)
            {
                int codigo = Rodar("fria", temporario);
                if (codigo != 0)
                {
                    return codigo;
                }

                // A primeira paga a leitura das DLLs do disco.
                if (volta > 0)
                {
                    frias.Add(File.ReadAllText(temporario));
                }
            }

            string saida = args.Length > 1 ? Path.GetFullPath(args[1]) : temporario;
            int resultado = Rodar(new[] { "tempos", saida }.Concat(frias).ToArray());
            if (resultado == 0)
            {
                Console.OutputEncoding = Encoding.UTF8;
                Console.WriteLine(File.ReadAllText(saida));
            }

            File.Delete(temporario);
            return resultado;
        }

        private static int Rodar(params string[] args)
        {
            string executavel = Process.GetCurrentProcess().MainModule.FileName;
            return Nativo.ExecutarEscondido(
                "\"" + executavel + "\" " + Interno + " " + string.Join(" ", args.Select(valor => "\"" + valor + "\"")));
        }
    }
}
