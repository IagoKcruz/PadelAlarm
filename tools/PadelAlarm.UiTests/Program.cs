using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace PadelAlarm.UiTests
{
    internal static class Program
    {
        private const string JaIsolado = "--isolado";
        private const string NaTelaDoUsuario = "--visivel";

        private static readonly Dictionary<string, Action<PastaDeTeste, Relatorio>> Roteiros =
            new Dictionary<string, Action<PastaDeTeste, Relatorio>>
            {
                { "sonda", RoteiroDeSonda.Executar },
                { "travado-grade", RoteiroTravado.ExecutarGrade },
                { "travado-configuracao", RoteiroTravado.ExecutarConfiguracao },
                { "grade", RoteiroDaGrade.Executar },
                { "dialogo-do-bip", RoteiroDosDialogos.ExecutarBip },
                { "horario-do-dia", RoteiroDosDialogos.ExecutarHorarioDoDia },
                { "cadastro", RoteiroDoCadastro.Executar },
                { "sons", RoteiroDosSons.Executar },
                { "sons-recusados", RoteiroDosSons.ExecutarRecusas },
                { "persistencia", RoteiroDaPersistencia.Executar },
                { "migracao", RoteiroDaMigracao.Executar },
                { "bip", RoteiroDoBip.Executar },
                { "capturas", RoteiroDeCapturas.Executar },
                { "bandeja", RoteiroDaBandeja.Executar }
            };

        private static int Main(string[] argumentos)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (argumentos.Length < 3 || !Roteiros.ContainsKey(argumentos[2]))
            {
                Console.WriteLine("Uso: PadelAlarm.UiTests <pasta do build> <pasta da rodada> <roteiro> [" + NaTelaDoUsuario + "]");
                Console.WriteLine("Roteiros: " + string.Join(", ", Roteiros.Keys));
                Console.WriteLine("O roteiro \"bandeja\" precisa de " + NaTelaDoUsuario + "; os outros rodam em uma area de trabalho escondida.");
                return 2;
            }

            if (!argumentos.Contains(JaIsolado) && !argumentos.Contains(NaTelaDoUsuario))
            {
                return AreaDeTrabalhoIsolada.Executar(string.Join(" ", new[] { Assembly.GetExecutingAssembly().Location }
                    .Concat(argumentos).Concat(new[] { JaIsolado }).Select(parte => "\"" + parte + "\"")));
            }

            return Rodar(argumentos[0], argumentos[1], argumentos[2]);
        }

        private static int Rodar(string origemDoApp, string rodada, string roteiro)
        {
            Relatorio relatorio = new Relatorio();
            int volumeAntes = VolumeDoChrome.LerOuCheio();
            try
            {
                Roteiros[roteiro](new PastaDeTeste(origemDoApp, Path.GetFullPath(Path.Combine(rodada, roteiro))), relatorio);
            }
            catch (Exception falha)
            {
                relatorio.Conferir("roteiro interrompido", false, falha.ToString());
            }

            relatorio.Conferir("volume do Chrome igual ao de antes", VolumeDoChrome.LerOuCheio() == volumeAntes);
            return relatorio.Falhas == 0 ? 0 : 1;
        }
    }
}
