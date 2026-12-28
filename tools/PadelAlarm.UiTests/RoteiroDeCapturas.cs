using System;
using System.IO;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Imagem de cada aba, com o modo ligado e desligado, no tamanho padrao e no minimo.</summary>
    internal static class RoteiroDeCapturas
    {
        private static readonly string[] Abas =
            { "Grade", "CadastroDeHorarios", "ConfiguracaoGeral", "RegistroDeBips", "Regras" };

        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            pasta.Gravar(CriarGradeVariada());
            GravarLog(pasta);
            using (AppAberto app = new AppAberto(pasta))
            {
                Fotografar(app, relatorio, "padrao-travado");
                app.LigarEdicao();
                Fotografar(app, relatorio, "padrao-editando");
                Nativo.Redimensionar(app.Janela, 100, 100);
                System.Threading.Thread.Sleep(400);
                Fotografar(app, relatorio, "minimo-editando");
                app.DesligarEdicao();
                Fotografar(app, relatorio, "minimo-travado");
                app.AbrirAba("CadastroDeHorarios");
                relatorio.Conferir("o cadastro cita os minutos proprios de sexta 08:30", app.Nome("Dias-3").Contains("sexta"), app.Nome("Dias-3"));
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }

            JObject comAviso = pasta.Ler();
            comAviso["padraoGlobal"]["somFinal"] = "sumiu.wav";
            comAviso["horarios"][1]["minutosPreFinal"] = 90;
            pasta.Gravar(comAviso);
            using (AppAberto app = new AppAberto(pasta))
            {
                Nativo.Redimensionar(app.Janela, 100, 100);
                System.Threading.Thread.Sleep(400);
                app.Capturar("minimo-com-avisos");
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }
        }

        private static void Fotografar(AppAberto app, Relatorio relatorio, string situacao)
        {
            foreach (string aba in Abas)
            {
                app.AbrirAba(aba);
                System.Threading.Thread.Sleep(250);
                app.Capturar(situacao + "-" + aba);
            }

            Nativo.Retangulo area = Nativo.ObterArea(app.Janela);
            relatorio.Nota(situacao + ": " + (area.Direita - area.Esquerda) + "x" + (area.Base - area.Topo) + " pixels");
        }

        /// <summary>Uma celula de cada tipo: travada, temporaria, com horario proprio e com minutos proprios.</summary>
        private static JObject CriarGradeVariada()
        {
            JObject configuracao = PastaDeTeste.CriarConfiguracao();
            JToken horarios = configuracao["horarios"];
            string amanha = DateTime.Today.AddDays(1).AddHours(6).ToString("yyyy-MM-dd HH:mm:ss");
            horarios[0]["dias"]["segunda"] = new JObject { ["cadeadoFechado"] = true, ["preFinalLigado"] = false };
            horarios[1]["dias"]["segunda"] = new JObject { ["cadeadoFechado"] = true, ["preFinalLigado"] = false, ["finalLigado"] = false };
            horarios[0]["dias"]["quarta"] = new JObject { ["cadeadoFechado"] = false, ["finalLigado"] = false, ["expiraEm"] = amanha };
            horarios[3]["dias"]["quinta"] = new JObject
            {
                ["cadeadoFechado"] = false,
                ["horarioProprio"] = new JObject { ["inicio"] = "10:00", ["fim"] = "11:30", ["minutosPreFinal"] = 15 }
            };
            horarios[2]["dias"]["sexta"] = new JObject
            {
                ["cadeadoFechado"] = true,
                ["finalLigado"] = false,
                ["horarioProprio"] = new JObject { ["minutosPreFinal"] = 5 }
            };
            return configuracao;
        }

        private static void GravarLog(PastaDeTeste pasta)
        {
            Directory.CreateDirectory(Path.Combine(pasta.Caminho, "logs"));
            File.WriteAllLines(Path.Combine(pasta.Caminho, "logs", "bips-" + DateTime.Today.ToString("yyyy-MM-dd") + ".txt"), new[]
            {
                "07:05:00  TOCOU      pre-final de quadra do horario 06:00-07:15 (bip-simples.wav)",
                "07:15:00  TOCOU      final de quadra do horario 06:00-07:15 (gongo.wav)",
                "08:20:00  NAO TOCOU  pre-final de quadra do horario 07:15-08:30, previsto para 28/12 08:20: o PadelAlarm estava pausado",
                "08:30:01  FALHA      Nao tocou o final de quadra do horario 07:15-08:30 (gongo.wav): O arquivo de som nao existe: gongo.wav"
            });
        }
    }
}
