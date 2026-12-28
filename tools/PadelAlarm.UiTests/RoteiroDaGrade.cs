using System;
using System.Windows.Automation;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Modo Edicao ligado: checkboxes, cadeado, dia, manha, tarde e pausa, conferidos no config.json.</summary>
    internal static class RoteiroDaGrade
    {
        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            pasta.Gravar(PastaDeTeste.CriarConfiguracao());
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Titulo("Modo Edicao ligado");
                app.LigarEdicao();
                relatorio.Conferir("a faixa amarela aparece", app.Existe("AvisoDeEdicaoLigada"));

                // O mesmo clique por mensagem que nao fez nada no roteiro "travado" precisa funcionar aqui.
                Mudar(app, pasta, relatorio, "clique: desmarca so o final", "1-segunda", () => app.Clicar("Segunda-1-BipFinal"));
                relatorio.Conferir("grava final desligado com vencimento",
                    Celula(pasta, 1, "segunda", "finalLigado") == "False" && Celula(pasta, 1, "segunda", "preFinalLigado") == null
                        && Celula(pasta, 1, "segunda", "expiraEm") != null,
                    Diferencas.Compactar(pasta.LerCelula(1, "segunda")));
                relatorio.Conferir("\"todos\" fica no meio-termo", app.Estado("Segunda-1-TodosOsBips") == ToggleState.Indeterminate);
                Mudar(app, pasta, relatorio, "clique: marca o final de novo", "1-segunda", () => app.Clicar("Segunda-1-BipFinal"));
                Mudar(app, pasta, relatorio, "desmarca so o pre-final", "1-segunda", () => app.Acionar("Segunda-1-BipPreFinal"));
                relatorio.Conferir("grava so o pre-final desligado",
                    Celula(pasta, 1, "segunda", "preFinalLigado") == "False" && Celula(pasta, 1, "segunda", "finalLigado") == null);
                Mudar(app, pasta, relatorio, "clique: fecha o cadeado", "1-segunda", () => app.Clicar("Segunda-1-Cadeado"));
                relatorio.Conferir("cadeado fechado guarda a alteracao sem vencimento",
                    Celula(pasta, 1, "segunda", "cadeadoFechado") == "True" && Celula(pasta, 1, "segunda", "expiraEm") == null
                        && Celula(pasta, 1, "segunda", "preFinalLigado") == "False",
                    Diferencas.Compactar(pasta.LerCelula(1, "segunda")));
                Mudar(app, pasta, relatorio, "abre o cadeado", "1-segunda", () => app.Acionar("Segunda-1-Cadeado"));
                relatorio.Conferir("abrir o cadeado desfaz a alteracao", app.Estado("Segunda-1-TodosOsBips") == ToggleState.On);
                Mudar(app, pasta, relatorio, "desmarca todos", "2-segunda", () => app.Acionar("Segunda-2-TodosOsBips"));
                relatorio.Conferir("os dois bips ficam desligados",
                    app.Estado("Segunda-2-BipFinal") == ToggleState.Off && app.Estado("Segunda-2-BipPreFinal") == ToggleState.Off);

                relatorio.Titulo("Dia, manha e tarde");
                Mudar(app, pasta, relatorio, "trava quarta 07:15", "2-quarta", () => app.Acionar("Quarta-2-Cadeado"));
                Mudar(app, pasta, relatorio, "clique: desativar manha so mexe na manha e pula a travada",
                    "1-quarta 3-quarta 4-quarta", () => app.Clicar("Quarta-Manha"));
                relatorio.Conferir("avisa da celula travada", app.Nome("ResultadoDaAcao").Contains("1 hor"), app.Nome("ResultadoDaAcao"));
                Mudar(app, pasta, relatorio, "desativar tarde so mexe na tarde (12:00 a 16:45)",
                    "5-quarta 6-quarta 7-quarta 8-quarta", () => app.Acionar("Quarta-Tarde"));
                Mudar(app, pasta, relatorio, "reativar manha", "1-quarta 3-quarta 4-quarta", () => app.Acionar("Quarta-Manha"));
                Mudar(app, pasta, relatorio, "reativar tarde", "5-quarta 6-quarta 7-quarta 8-quarta", () => app.Acionar("Quarta-Tarde"));
                Mudar(app, pasta, relatorio, "desativar dia pula a travada",
                    "1-quarta 3-quarta 4-quarta 5-quarta 6-quarta 7-quarta 8-quarta 9-quarta 10-quarta 11-quarta 12-quarta",
                    () => app.Clicar("Quarta-Dia"));
                relatorio.Conferir("a travada segue ligada", app.Estado("Quarta-2-TodosOsBips") == ToggleState.On);
                app.Capturar("grade-dia-desativado");
                Mudar(app, pasta, relatorio, "reativar dia",
                    "1-quarta 3-quarta 4-quarta 5-quarta 6-quarta 7-quarta 8-quarta 9-quarta 10-quarta 11-quarta 12-quarta",
                    () => app.Acionar("Quarta-Dia"));

                relatorio.Titulo("Menu da celula");
                app.Clicar("Sexta-3-Menu");
                AutomationElement titulo = null;
                Espera.Ate(() => (titulo = app.ProcurarPorNome("Sexta, 08:30-09:45")) != null);
                relatorio.Conferir("3 pontinhos abrem o menu daquele dia e horario", titulo != null);
                AutomationElement voltar = app.ProcurarPorNome("Voltar ao molde", ControlType.MenuItem);
                relatorio.Conferir("\"Voltar ao molde\" desabilitado em celula sem nada proprio", voltar != null && !voltar.Current.IsEnabled);
                if (titulo != null)
                {
                    app.CapturarDono(titulo, "menu-da-celula");
                }

                relatorio.Conferir("Esc fecha o menu", app.FecharMenu());

                relatorio.Titulo("Pausa");
                app.Acionar("PausarOuRetomarOsBips");
                relatorio.Conferir("pausar aparece no cabecalho", Espera.Ate(() => app.Nome("EstadoDosBips").StartsWith("PAUSADO")));
                app.Capturar("grade-pausado");
                app.Acionar("PausarOuRetomarOsBips");
                relatorio.Conferir("retomar", Espera.Ate(() => app.Nome("EstadoDosBips").StartsWith("Rodando")));

                app.DesligarEdicao();
                JObject antes = pasta.Ler();
                app.Clicar("Sabado-1-TodosOsBips");
                app.Acionar("Sabado-Dia");
                System.Threading.Thread.Sleep(300);
                relatorio.Conferir("desligar o modo trava de novo", Diferencas.Listar(antes, pasta.Ler()) == string.Empty);
                relatorio.Conferir("nenhuma falha no log", !pasta.LerLog().Contains("FALHA"), pasta.LerLog());
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }
        }

        private static void Mudar(
            AppAberto app, PastaDeTeste pasta, Relatorio relatorio, string descricao, string esperado, Action acao)
        {
            JObject antes = pasta.Ler();
            string mudou = string.Empty;
            acao();
            Espera.Ate(() => (mudou = Diferencas.Listar(antes, pasta.Ler())) != string.Empty, 2000);
            relatorio.Conferir(descricao, mudou == esperado, mudou == esperado ? null : "mudou: " + mudou);
        }

        private static string Celula(PastaDeTeste pasta, int id, string dia, string campo)
        {
            return pasta.LerCelula(id, dia)[campo]?.ToString();
        }
    }
}
