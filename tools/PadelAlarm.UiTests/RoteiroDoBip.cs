using System;
using System.Threading;

namespace PadelAlarm.UiTests
{
    /// <summary>
    /// Espera os dois bips de um horario que acaba em seguida. E o unico roteiro que passa de um minuto: depende do
    /// relogio de verdade.
    /// </summary>
    internal static class RoteiroDoBip
    {
        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            if (VolumeDoChrome.Ler() != null)
            {
                relatorio.Nota("pulado: o Chrome esta com audio aberto e o bip abaixaria a musica");
                return;
            }

            // Folga para o app abrir antes do pre-final.
            DateTime preFinal = DateTime.Now.AddSeconds(15);
            preFinal = preFinal.AddTicks(-(preFinal.Ticks % TimeSpan.TicksPerMinute)).AddMinutes(1);
            DateTime final = preFinal.AddMinutes(1);
            Newtonsoft.Json.Linq.JObject configuracao = PastaDeTeste.CriarConfiguracao(
                final.AddMinutes(-60).ToString("HH:mm") + "-" + final.ToString("HH:mm"));
            configuracao["padraoGlobal"]["minutosPreFinal"] = 1;
            pasta.Gravar(configuracao);
            using (AppAberto app = new AppAberto(pasta))
            {
                Nativo.FecharJanela(app.Janela);
                Espera.Ate(() => app.Janelas.Count == 0);
                Thread.Sleep(Math.Max(0, (int)(preFinal - DateTime.Now).TotalMilliseconds));
                relatorio.Conferir("pre-final toca na hora com a janela fechada",
                    Espera.Ate(() => pasta.LerLog().Contains("TOCOU"), 6000), pasta.LerLog());
                Thread.Sleep(Math.Max(0, (int)(final - DateTime.Now).TotalMilliseconds));
                relatorio.Conferir("final toca na hora", Espera.Ate(() => pasta.LerLog().Contains("gongo.wav"), 6000), pasta.LerLog());
                Nativo.ClicarNaBandeja(app.Id, Nativo.WmLButtonUp);
                Espera.Ate(() => app.Janela != IntPtr.Zero);
                relatorio.Conferir("o cabecalho mostra o ultimo bip", app.Nome("EstadoDosBips").Contains(final.ToString("HH:mm")), app.Nome("EstadoDosBips"));
                app.AbrirAba("RegistroDeBips");
                Espera.Ate(() => app.Existe("SituacaoDoRegistro") || app.Existe("RegistroDeBipsDoDia"));
                app.Capturar("registro-com-bips");
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }
        }
    }
}
