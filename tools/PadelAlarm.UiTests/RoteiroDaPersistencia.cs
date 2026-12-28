using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Automation;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Fechar a janela, desligar, reabrir e o que sobrevive a virada do dia.</summary>
    internal static class RoteiroDaPersistencia
    {
        private const string Formato = "yyyy-MM-dd HH:mm:ss";

        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            pasta.Gravar(PastaDeTeste.CriarConfiguracao());
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Titulo("Fechar a janela");
                app.LigarEdicao();
                app.Acionar("Segunda-1-BipFinal");
                app.Acionar("Segunda-1-Cadeado");
                app.Acionar("Terca-1-BipFinal");
                app.Acionar("Quarta-1-BipFinal");
                Espera.Ate(() => pasta.LerCelula(1, "quarta")["finalLigado"] != null);
                Nativo.FecharJanela(app.Janela);
                relatorio.Conferir("a janela some e o processo continua", Espera.Ate(() => app.Janelas.Count == 0) && !app.Encerrou);
                Nativo.ClicarNaBandeja(app.Id, Nativo.WmLButtonUp);
                relatorio.Conferir("clique no icone reabre", Espera.Ate(() => app.Janela != IntPtr.Zero));
                relatorio.Conferir("reabre com o Modo Edicao desligado", app.Estado("ModoEdicao") == ToggleState.Off);

                relatorio.Titulo("Abrir o programa de novo");
                Nativo.FecharJanela(app.Janela);
                Espera.Ate(() => app.Janelas.Count == 0);
                using (Process segunda = Process.Start(
                    new ProcessStartInfo(pasta.Executavel) { UseShellExecute = false, WorkingDirectory = pasta.Caminho }))
                {
                    GrupoDeProcessos.Incluir(segunda);
                    relatorio.Conferir("a segunda copia encerra sozinha", segunda.WaitForExit(6000));
                }

                relatorio.Conferir("e a primeira mostra a janela", Espera.Ate(() => app.Janela != IntPtr.Zero) && !app.Encerrou);

                relatorio.Titulo("Fechar com um dialogo aberto");
                app.LigarEdicao();
                app.AbrirMenuDaCelula("Segunda", 5, "Configurar os bips");
                app.Esperar("Salvar");
                Nativo.FecharJanela(app.Janela);
                Espera.Ate(() => app.Janelas.Count == 0, 1500);
                relatorio.Nota("janelas depois do WM_CLOSE com dialogo aberto: " + app.Janelas.Count);
                if (app.Existe("Cancelar"))
                {
                    app.Acionar("Cancelar");
                    app.EsperarSumir("Cancelar");
                }

                Nativo.ClicarNaBandeja(app.Id, Nativo.WmLButtonUp);
                Espera.Ate(() => app.Janela != IntPtr.Zero);

                relatorio.Titulo("Menu da bandeja");
                app.AbrirMenuDaBandeja("Pausar os bips");
                relatorio.Conferir("pausar pela bandeja pede confirmacao", app.FecharMensagem("PausarOsBips") != null);
                relatorio.Conferir("pausar pela bandeja", Espera.Ate(() => app.Nome("EstadoDosBips").StartsWith("PAUSADO")));
                app.AbrirMenuDaBandeja("Desligar programa");
                relatorio.Conferir("desligar pede confirmacao", app.FecharMensagem("Cancelar", "mensagem-desligar") != null);
                relatorio.Conferir("cancelar mantem rodando", !app.EsperarEncerrar(800));
                relatorio.Conferir("\"Desligar programa\" encerra o processo", app.Desligar());
            }

            JObject salvo = pasta.Ler();
            DateTime agora = DateTime.Now;
            relatorio.Nota("vencimento gravado para terca: " + salvo["horarios"][0]["dias"]["terca"]["expiraEm"]);

            // Em vez de esperar a virada do dia ou mexer no relogio do PC.
            salvo["horarios"][0]["dias"]["terca"]["expiraEm"] = agora.AddMinutes(-1).ToString(Formato);
            salvo["horarios"][0]["dias"]["quarta"]["expiraEm"] = agora.AddSeconds(12).ToString(Formato);
            pasta.Gravar(salvo);
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Titulo("Reabrir e virada do dia");
                relatorio.Conferir("Modo Edicao desligado", app.Estado("ModoEdicao") == ToggleState.Off);
                relatorio.Conferir("a pausa nao persiste", app.Nome("EstadoDosBips").StartsWith("Rodando"));
                relatorio.Conferir("cadeado fechado: final continua desligado", app.Estado("Segunda-1-BipFinal") == ToggleState.Off
                    && app.Estado("Segunda-1-Cadeado") == ToggleState.On);
                relatorio.Conferir("cadeado aberto vencido com o app fechado: volta ligado", app.Estado("Terca-1-BipFinal") == ToggleState.On);
                relatorio.Conferir("cadeado aberto ainda no prazo: continua desligado", app.Estado("Quarta-1-BipFinal") == ToggleState.Off);
                relatorio.Conferir("ao vencer com o app aberto a tela religa sozinha",
                    Espera.Ate(() => app.Estado("Quarta-1-BipFinal") == ToggleState.On, 16000));
                relatorio.Conferir("e o config.json tambem", Espera.Ate(() => pasta.LerCelula(1, "quarta")["finalLigado"] == null)
                    && pasta.LerCelula(1, "terca")["finalLigado"] == null);
                relatorio.Conferir("a celula travada nao foi tocada", (string)pasta.LerCelula(1, "segunda")["finalLigado"] == "False"
                    && (bool)pasta.LerCelula(1, "segunda")["cadeadoFechado"]);
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }
        }
    }
}
