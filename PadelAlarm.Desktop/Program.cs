using System;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Mensagens;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Infrastructure.Storage;

namespace PadelAlarm.Desktop
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            string pastaDoExecutavel = AppDomain.CurrentDomain.BaseDirectory;
            using (InstanciaUnica doExecutavel = new InstanciaUnica(pastaDoExecutavel))
            {
                if (!doExecutavel.Assumir())
                {
                    return;
                }

                // Duas copias em pastas sem gravacao dividem a alternativa; a trava do executavel nao as separa.
                PastaDeDados dados = PastaDeDados.Localizar(pastaDoExecutavel, CaminhosDoApp.PastaAlternativa);
                using (InstanciaUnica dosDados =
                    dados.UsaAlternativa ? new InstanciaUnica(CaminhosDoApp.PastaAlternativa) : null)
                {
                    if (dosDados == null || dosDados.Assumir())
                    {
                        Executar(dados, doExecutavel, dosDados);
                    }
                }
            }
        }

        private static void Executar(PastaDeDados dados, InstanciaUnica doExecutavel, InstanciaUnica dosDados)
        {
            using (ServiceProvider provider =
                ConfiguradorDeServicos.Criar(dados.Preparar(PermissaoDaPasta.LiberarParaTodos)))
            {
                IRegistroDeBips registro = provider.GetRequiredService<IRegistroDeBips>();
                IMensageiro mensageiro = provider.GetRequiredService<IMensageiro>();

                // Um erro de tela nao pode derrubar o processo, senao ninguem mais ouve bip nenhum.
                Application.ThreadException += (remetente, argumentos) =>
                {
                    registro.RegistrarFalha("Erro na tela: " + argumentos.Exception.Message);
                    mensageiro.Informar(DescricaoDeErro.Descrever(argumentos.Exception));
                };
                AppDomain.CurrentDomain.UnhandledException += (remetente, argumentos) =>
                    registro.RegistrarFalha("Erro que encerrou o programa: " + argumentos.ExceptionObject);

                if (dados.Aviso != null)
                {
                    registro.RegistrarAviso(dados.Aviso);
                }

                // Le e migra o config.json ja, antes de existir tela ou agendador que dependa dele.
                _ = provider.GetRequiredService<IConfiguracaoService>().Atual;

                using (AplicativoNaBandeja aplicativo =
                    ActivatorUtilities.CreateInstance<AplicativoNaBandeja>(provider, (Action)provider.Dispose))
                {
                    aplicativo.Iniciar();
                    doExecutavel.Escutar(aplicativo.AbrirAPedido);
                    dosDados?.Escutar(aplicativo.AbrirAPedido);
                    Application.Run(aplicativo);
                }
            }
        }
    }
}
