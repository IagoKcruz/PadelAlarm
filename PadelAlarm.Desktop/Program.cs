using System;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Mensagens;
using PadelAlarm.Desktop.Startup;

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

            string pasta = AppDomain.CurrentDomain.BaseDirectory;
            using (InstanciaUnica instancia = new InstanciaUnica(pasta))
            {
                if (!instancia.Assumir())
                {
                    return;
                }

                using (ServiceProvider provider = ConfiguradorDeServicos.Criar(pasta))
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

                    using (AplicativoNaBandeja aplicativo =
                        ActivatorUtilities.CreateInstance<AplicativoNaBandeja>(provider, (Action)provider.Dispose))
                    {
                        aplicativo.Iniciar();
                        instancia.Escutar(aplicativo.AbrirAPedido);
                        Application.Run(aplicativo);
                    }
                }
            }
        }
    }
}
