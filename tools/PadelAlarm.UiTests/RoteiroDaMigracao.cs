using System;
using System.IO;
using System.Linq;
using System.Windows.Automation;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Abre um config.json da versao 1, um corrompido e um de versao mais nova.</summary>
    internal static class RoteiroDaMigracao
    {
        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            relatorio.Titulo("config.json da versao 1");
            JObject antigo = CriarVersao1();
            pasta.Gravar(antigo);
            byte[] original = File.ReadAllBytes(pasta.Configuracao);
            string copia = Path.Combine(pasta.Caminho, "config.v1.bak.json");
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Conferir("abre", app.Abriu);
                JObject migrado = pasta.Ler();
                relatorio.Conferir("grava como versao 3", (int)migrado["versaoDoEsquema"] == 3);
                relatorio.Conferir("guarda o original em config.v1.bak.json",
                    File.Exists(copia) && File.ReadAllBytes(copia).SequenceEqual(original));
                string mudou = Diferencas.Listar(antigo, SemFinalLigado(migrado));
                relatorio.Conferir("so a versao e o campo finalLigado mudam", mudou == "versao versaoDoEsquema", mudou);
                string log = pasta.LerLog();
                relatorio.Conferir("registra a pasta em uso", log.Contains("ficam em " + pasta.Caminho), log);
                relatorio.Conferir("registra os dois saltos sem marcar falha",
                    log.Contains("da versão 1 para a 2") && log.Contains("da versão 2 para a 3") && !log.Contains("FALHA"), log);
                relatorio.Conferir("a tela mostra a celula travada", app.Estado("Terca-1-Cadeado") == ToggleState.On
                    && app.Estado("Terca-1-BipPreFinal") == ToggleState.Off && app.Estado("Terca-1-BipFinal") == ToggleState.On);
                relatorio.Conferir("a tela mostra o horario com pre-final desligado", app.Estado("Sexta-2-BipPreFinal") == ToggleState.Off);
                relatorio.Conferir("a alteracao temporaria no prazo continua", app.Estado("Domingo-3-BipFinal") == ToggleState.Off);
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }

            byte[] depois = File.ReadAllBytes(pasta.Configuracao);
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Conferir("abrir de novo nao migra nem regrava", File.ReadAllBytes(pasta.Configuracao).SequenceEqual(depois)
                    && Directory.GetFiles(pasta.Caminho, "config*.json*").Length == 2);
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }

            relatorio.Titulo("config.json corrompido");
            File.WriteAllText(pasta.Configuracao, "{ \"versaoDoEsquema\": 3, \"horarios\": [");
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Conferir("abre mesmo assim", app.Abriu);
                relatorio.Conferir("preserva o arquivo em config.json.bak", File.Exists(pasta.Configuracao + ".bak"));
                relatorio.Conferir("registra a falha no log", pasta.LerLog().Contains("FALHA"));
                app.Capturar("config-corrompido");
                relatorio.Conferir("a tela avisa que a grade nao foi lida",
                    app.ProcurarPorTrecho("config.json") != null, "nada na tela cita o config.json");
                app.AbrirAba("RegistroDeBips");
                System.Threading.Thread.Sleep(250);
                app.Capturar("config-corrompido-registro");
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }

            ExecutarVersaoMaisNova(pasta, relatorio);
        }

        private static void ExecutarVersaoMaisNova(PastaDeTeste pasta, Relatorio relatorio)
        {
            relatorio.Titulo("config.json de versao mais nova");
            JObject novo = PastaDeTeste.CriarConfiguracao("06:00-07:15");
            novo["versaoDoEsquema"] = 99;
            pasta.Gravar(novo);
            byte[] original = File.ReadAllBytes(pasta.Configuracao);
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Conferir("abre mesmo assim", app.Abriu);
                relatorio.Conferir("a tela avisa que o arquivo e de versao mais nova",
                    app.ProcurarPorTrecho("versão mais nova") != null);
                app.Capturar("config-mais-novo");
                app.LigarEdicao();
                app.AbrirAba("ConfiguracaoGeral");
                app.Clicar("TocarOBipFinal");
                string mensagem = app.FecharMensagem("OK", "config-mais-novo-recusa");
                relatorio.Conferir("mudar algo mostra por que nao gravou",
                    mensagem != null && mensagem.Contains("versão mais nova"), mensagem);
                relatorio.Conferir("e a caixa volta ao que era", app.Estado("TocarOBipFinal") == ToggleState.On);
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }

            relatorio.Conferir("config.json identico depois de encerrar",
                File.ReadAllBytes(pasta.Configuracao).SequenceEqual(original));
        }

        private static JObject CriarVersao1()
        {
            JObject antigo = PastaDeTeste.CriarConfiguracao("06:00-07:15", "07:15-08:30", "20:30-21:45");
            antigo.Remove("versaoDoEsquema");
            antigo["versao"] = 1;
            foreach (JObject horario in antigo["horarios"].Cast<JObject>())
            {
                horario.Remove("finalLigado");
                horario["preFinalLigado"] = true;
                horario["minutosPreFinal"] = 10;
            }

            antigo["horarios"][1]["preFinalLigado"] = false;
            antigo["horarios"][1]["minutosPreFinal"] = 5;
            antigo["horarios"][0]["dias"]["terca"]["cadeadoFechado"] = true;
            antigo["horarios"][0]["dias"]["terca"]["preFinalLigado"] = false;
            antigo["horarios"][2]["dias"]["domingo"]["finalLigado"] = false;
            antigo["horarios"][2]["dias"]["domingo"]["expiraEm"] =
                DateTime.Today.AddDays(((7 - (int)DateTime.Today.DayOfWeek) % 7) + 1).ToString("yyyy-MM-dd HH:mm:ss");
            return antigo;
        }

        private static JObject SemFinalLigado(JObject migrado)
        {
            JObject copia = (JObject)migrado.DeepClone();
            foreach (JObject horario in copia["horarios"].Cast<JObject>())
            {
                horario.Remove("finalLigado");
            }

            return copia;
        }
    }
}
