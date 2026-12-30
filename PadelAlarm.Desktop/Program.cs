using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Mensagens;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Infrastructure.Atualizacao;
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

            if (!Abrir())
            {
                // Ja sem trava nenhuma: esta mensagem pode ficar aberta por horas.
                new Mensageiro().Informar(Textos.OutraCopiaAberta);
            }
        }

        /// <summary>Falso se outra copia do programa esta usando os mesmos dados.</summary>
        private static bool Abrir()
        {
            string pastaDoExecutavel = AppDomain.CurrentDomain.BaseDirectory;
            using (InstanciaUnica instancia = new InstanciaUnica(pastaDoExecutavel))
            {
                if (!instancia.Assumir())
                {
                    return true;
                }

                PastaDeDados dados = PastaDeDados.Localizar(pastaDoExecutavel, CaminhosDoApp.PastaAlternativa);
                using (TravaDosDados dosDados =
                    dados.PrecisaDaTravaDosDados ? new TravaDosDados(CaminhosDoApp.PastaAlternativa) : null)
                {
                    if (dosDados?.Assumir() == false)
                    {
                        return false;
                    }

                    Executar(dados, instancia);
                    return true;
                }
            }
        }

        private static void Executar(PastaDeDados dados, InstanciaUnica instancia)
        {
            CaminhosDoApp caminhos = dados.Preparar(PermissaoDaPasta.LiberarParaTodos);
            using (ServiceProvider provider = ConfiguradorDeServicos.Criar(caminhos))
            {
                IRegistroDeBips registro = provider.GetRequiredService<IRegistroDeBips>();
                IMensageiro mensageiro = provider.GetRequiredService<IMensageiro>();

                // Um erro de tela nao pode derrubar o processo, senao ninguem mais ouve bip nenhum.
                Application.ThreadException += (remetente, argumentos) =>
                {
                    registro.RegistrarFalha(Modelo.Preencher(Textos.RegistroErroNaTela, argumentos.Exception.Message));
                    mensageiro.Informar(DescricaoDeErro.Descrever(argumentos.Exception));
                };
                AppDomain.CurrentDomain.UnhandledException += (remetente, argumentos) =>
                    registro.RegistrarFalha(Modelo.Preencher(Textos.RegistroErroFatal, argumentos.ExceptionObject));

                registro.RegistrarAviso(Modelo.Preencher(Textos.RegistroDeAbertura, VersaoDoPrograma.Numero));

                // Na instalacao comum esta linha so encheria a aba "Registro de bips".
                if (caminhos.PastaBase != AppDomain.CurrentDomain.BaseDirectory)
                {
                    registro.RegistrarAviso(Modelo.Preencher(Textos.RegistroDaPastaEmUso, caminhos.PastaBase));
                }

                foreach (string aviso in caminhos.Avisos)
                {
                    registro.RegistrarAviso(aviso);
                }

                // Le e migra o config.json ja, antes de existir tela ou agendador que dependa dele.
                _ = provider.GetRequiredService<IConfiguracaoService>().Atual;

                using (AplicativoNaBandeja aplicativo =
                    ActivatorUtilities.CreateInstance<AplicativoNaBandeja>(provider, (Action)provider.Dispose))
                {
                    aplicativo.Iniciar();
                    instancia.Escutar(aplicativo.AbrirAPedido);

                    // Fora desta thread: um caminho de rede fora do ar pode levar varios segundos para responder.
                    _ = Task.Run(() => provider.GetRequiredService<CorretorDoInicioAutomatico>().Conferir());
                    Application.Run(aplicativo);
                }
            }
        }
    }
}
