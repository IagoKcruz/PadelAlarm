using System;
using System.Windows.Automation;

namespace PadelAlarm.UiTests
{
    /// <summary>Curto de proposito: e o unico que precisa abrir na tela de quem esta usando o PC.</summary>
    internal static class RoteiroDaBandeja
    {
        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            pasta.Gravar(PastaDeTeste.CriarConfiguracao());
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Conferir("o Windows mostra o icone na bandeja", TemIcone(app));
                app.LigarEdicao();
                app.DesligarEdicao();
                relatorio.Conferir("o menu da bandeja abre depois de ligar e desligar o Modo Edicao", AbrirEFecharMenu(app));
                Nativo.FecharJanela(app.Janela);
                relatorio.Conferir("fechar a janela mantem processo e icone",
                    Espera.Ate(() => app.Janelas.Count == 0) && !app.Encerrou && TemIcone(app));
                Nativo.ClicarNaBandeja(app.Id, Nativo.WmLButtonUp);
                relatorio.Conferir("clique no icone reabre a janela", Espera.Ate(() => app.Janela != IntPtr.Zero));
                relatorio.Conferir("\"Desligar programa\" encerra o processo", app.Desligar());
            }
        }

        private static bool AbrirEFecharMenu(AppAberto app)
        {
            Nativo.ClicarNaBandeja(app.Id, Nativo.WmRButtonUp);
            AutomationElement item = null;
            bool abriu = Espera.Ate(() => (item = app.ProcurarPorNome("Desligar programa", ControlType.MenuItem)) != null, 2500);
            if (abriu)
            {
                app.ApertarEsc(item);
                Espera.Ate(() => app.ProcurarPorNome("Desligar programa", ControlType.MenuItem) == null, 2000);
            }

            return abriu;
        }

        private static bool TemIcone(AppAberto app)
        {
            return Nativo.LocalizarBandeja(app.Id) != IntPtr.Zero;
        }
    }
}
