using System;
using System.Linq;
using System.Windows.Automation;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Dialogo do bip com os tres escopos, horario proprio de um dia e "Voltar ao molde".</summary>
    internal static class RoteiroDosDialogos
    {
        private const string Final = "HabilitarBipFinalDeQuadra";
        private const string PreFinal = "HabilitarBipPreFinalDeQuadra";
        private const string Dias = "AplicarATodosOsDiasDesteHorario";
        private const string Grade = "AplicarATodosOsDiasEHorarios";
        private const string AbrirBips = "Configurar os bips";
        private const string AbrirHorario = "Mudar início e fim neste dia";
        private const string Voltar = "Voltar ao molde";

        private static readonly string[] NomesDosDias =
            { "Segunda", "Terca", "Quarta", "Quinta", "Sexta", "Sabado", "Domingo" };

        public static void ExecutarBip(PastaDeTeste pasta, Relatorio relatorio)
        {
            Executar(pasta, relatorio, PastaDeTeste.CriarConfiguracao(), TestarEscopos);
        }

        public static void ExecutarHorarioDoDia(PastaDeTeste pasta, Relatorio relatorio)
        {
            JObject configuracao = PastaDeTeste.CriarConfiguracao();
            JToken horario = configuracao["horarios"].Single(item => (int)item["id"] == 2);
            horario["dias"]["terca"]["horarioProprio"] = new JObject { ["minutosPreFinal"] = 15 };
            Executar(pasta, relatorio, configuracao, TestarHorarioDoDia);
        }

        private static void Executar(
            PastaDeTeste pasta,
            Relatorio relatorio,
            JObject configuracao,
            Action<AppAberto, PastaDeTeste, Relatorio> testar)
        {
            pasta.Gravar(configuracao);
            using (AppAberto app = new AppAberto(pasta))
            {
                app.LigarEdicao();
                testar(app, pasta, relatorio);
                relatorio.Conferir("nenhuma falha no log", !pasta.LerLog().Contains("FALHA"), pasta.LerLog());
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }
        }

        private static void TestarEscopos(AppAberto app, PastaDeTeste pasta, Relatorio relatorio)
        {
            relatorio.Titulo("Dialogo do bip: os dois escopos em Nao");
            JObject antes = pasta.Ler();
            app.AbrirMenuDaCelula("Terca", 2, AbrirBips);
            app.Esperar("Salvar");
            relatorio.Conferir("titulo diz dia e horario", app.Nome("TituloDoDialogo") == "Terça, 07:15-08:30", app.Nome("TituloDoDialogo"));
            app.Acionar(Final);
            app.DefinirNumero("MinutosDoPreFinal", 15);
            app.CapturarDialogo("TituloDoDialogo", "dialogo-bip-so-a-celula");
            relatorio.Nota(app.Nome("OQueSeraAplicado") + " " + app.Nome("OndeSeraAplicado"));
            Salvar(app, "Salvar");
            Conferir(relatorio, pasta, antes, "so a celula muda", "2-terca");
            relatorio.Conferir("final desligado, pre-final intacto, 15 minutos so no dia",
                (string)pasta.LerCelula(2, "terca")["finalLigado"] == "False" && pasta.LerCelula(2, "terca")["preFinalLigado"] == null
                    && (int?)pasta.LerCelula(2, "terca")["horarioProprio"]?["minutosPreFinal"] == 15,
                Diferencas.Compactar(pasta.LerCelula(2, "terca")));

            relatorio.Titulo("Dialogo do bip: cancelar");
            antes = pasta.Ler();
            app.AbrirMenuDaCelula("Terca", 3, AbrirBips);
            app.Acionar(PreFinal);
            app.Clicar(Grade + "Sim");
            Salvar(app, "Cancelar");
            Conferir(relatorio, pasta, antes, "cancelar nao muda nada", string.Empty);

            relatorio.Titulo("Dialogo do bip: todos os dias deste horario");
            app.Acionar("Quinta-3-BipPreFinal");
            app.Acionar("Quinta-3-Cadeado");
            Espera.Ate(() => (bool)pasta.LerCelula(3, "quinta")["cadeadoFechado"]);
            antes = pasta.Ler();
            app.AbrirMenuDaCelula("Segunda", 3, AbrirBips);
            app.Acionar(PreFinal);
            app.DefinirNumero("MinutosDoPreFinal", 20);
            app.Clicar(Dias + "Sim");
            app.CapturarDialogo("TituloDoDialogo", "dialogo-bip-todos-os-dias");
            relatorio.Nota(app.Nome("OQueSeraAplicado") + " " + app.Nome("OndeSeraAplicado"));
            Salvar(app, "Salvar");
            ConferirSoHorario(relatorio, pasta, antes, 3);
            relatorio.Conferir("pre-final desligado nos 7 dias, final ligado nos 7",
                ContarDias(app, 3, "BipPreFinal", ToggleState.Off) == 7 && ContarDias(app, 3, "BipFinal", ToggleState.On) == 7);
            relatorio.Conferir("20 minutos no horario", (int?)pasta.LerHorario(3)["minutosPreFinal"] == 20);

            antes = pasta.Ler();
            app.AbrirMenuDaCelula("Segunda", 3, AbrirBips);
            app.Acionar(PreFinal);
            app.Clicar(Dias + "Sim");
            Salvar(app, "Salvar");
            ConferirSoHorario(relatorio, pasta, antes, 3);
            relatorio.Conferir("religar passa por cima do cadeado de quinta",
                ContarDias(app, 3, "BipPreFinal", ToggleState.On) == 7, "ligados: " + ContarDias(app, 3, "BipPreFinal", ToggleState.On));
            relatorio.Conferir("o cadeado de quinta continua fechado", (bool)pasta.LerCelula(3, "quinta")["cadeadoFechado"]);

            relatorio.Titulo("Dialogo do bip: todos os dias e horarios");
            app.AbrirMenuDaCelula("Sexta", 5, AbrirBips);
            app.Acionar(Final);
            app.Clicar(Dias + "Sim");
            app.Clicar(Grade + "Sim");
            relatorio.Conferir("o primeiro escopo fica desabilitado", Espera.Ate(() => !app.Esperar(Dias + "Sim").Current.IsEnabled));
            relatorio.Conferir("a tela explica que a grade inteira manda", app.Existe("EscopoJaIncluido"));
            app.CapturarDialogo("TituloDoDialogo", "dialogo-bip-grade-inteira");
            relatorio.Nota(app.Nome("OQueSeraAplicado") + " " + app.Nome("OndeSeraAplicado"));
            Salvar(app, "Salvar");
            int desligados = Enumerable.Range(1, 12).Sum(id => ContarDias(app, id, "BipFinal", ToggleState.Off));
            relatorio.Conferir("final desligado nas 84 celulas, inclusive a travada", desligados == 84, "desligados: " + desligados);
            int ligados = Enumerable.Range(1, 12).Sum(id => ContarDias(app, id, "BipPreFinal", ToggleState.On));
            relatorio.Conferir("pre-final intacto nas 84", ligados == 84, "ligados: " + ligados);
            relatorio.Conferir("os 15 minutos proprios de terca 07:15 ficam",
                (int?)pasta.LerCelula(2, "terca")["horarioProprio"]?["minutosPreFinal"] == 15);
        }

        private static void TestarHorarioDoDia(AppAberto app, PastaDeTeste pasta, Relatorio relatorio)
        {
            relatorio.Titulo("Horario so de um dia");
            JObject antes = pasta.Ler();
            app.AbrirMenuDaCelula("Terca", 4, AbrirHorario);
            app.Esperar("Salvar");
            app.MudarHora("Inicio", Tecla.Baixo);
            app.MudarHora("Fim", Tecla.Baixo);
            relatorio.Nota(app.Nome("SituacaoDoPeriodo"));
            app.CapturarDialogo("SituacaoDoPeriodo", "dialogo-horario-do-dia");
            Salvar(app, "Salvar");
            Conferir(relatorio, pasta, antes, "10:45-12:00 vira 09:45-11:00 so na terca", "4-terca");
            JToken proprio = pasta.LerCelula(4, "terca")["horarioProprio"];
            relatorio.Conferir("grava o periodo proprio", (string)proprio?["inicio"] == "09:45" && (string)proprio["fim"] == "11:00",
                Diferencas.Compactar(proprio));

            app.AbrirMenuDaCelula("Terca", 5, AbrirHorario);
            app.Esperar("Salvar");
            app.MudarHora("Inicio", Tecla.Baixo);
            relatorio.Conferir("12:00 para 11:00 cabe na terca", Espera.Ate(() => app.Esperar("Salvar").Current.IsEnabled));
            Salvar(app, "Salvar");
            relatorio.Conferir("grava terca 11:00-13:15",
                (string)pasta.LerCelula(5, "terca")["horarioProprio"]?["inicio"] == "11:00");
            app.Capturar("grade-horario-proprio");

            antes = pasta.Ler();
            app.AbrirMenuDaCelula("Quarta", 5, AbrirHorario);
            app.Esperar("Salvar");
            app.MudarHora("Inicio", Tecla.Baixo);
            relatorio.Conferir("a mesma mudanca na quarta e recusada", Espera.Ate(() => !app.Esperar("Salvar").Current.IsEnabled),
                app.Nome("SituacaoDoPeriodo"));
            app.CapturarDialogo("SituacaoDoPeriodo", "dialogo-horario-sobreposto");
            Salvar(app, "Cancelar");
            Conferir(relatorio, pasta, antes, "a recusa nao muda nada", string.Empty);

            relatorio.Titulo("Voltar ao molde");
            app.AbrirMenuDaCelula("Terca", 4, Voltar);
            string recusa = app.FecharMensagem("OK", "mensagem-voltar-recusado");
            relatorio.Conferir("voltar terca 10:45-12:00 e recusado enquanto 11:00-13:15 ocupa o lugar", recusa != null, recusa);
            Conferir(relatorio, pasta, antes, "a recusa nao muda nada", string.Empty);
            app.AbrirMenuDaCelula("Terca", 5, Voltar);
            relatorio.Conferir("terca 12:00 volta", Espera.Ate(() => pasta.LerCelula(5, "terca")["horarioProprio"] == null));
            app.AbrirMenuDaCelula("Terca", 4, Voltar);
            relatorio.Conferir("terca 10:45 volta", Espera.Ate(() => pasta.LerCelula(4, "terca")["horarioProprio"] == null));
            antes = pasta.Ler();
            app.AbrirMenuDaCelula("Terca", 2, Voltar);
            relatorio.Conferir("minutos proprios de terca 07:15 voltam", Espera.Ate(() => pasta.LerCelula(2, "terca")["horarioProprio"] == null));
            Conferir(relatorio, pasta, antes, "e nada mais muda", "2-terca");
        }

        private static void Salvar(AppAberto app, string botao)
        {
            app.Acionar(botao);
            if (!app.EsperarSumir("Cancelar"))
            {
                throw new InvalidOperationException("O dialogo nao fechou com " + botao);
            }
        }

        private static void Conferir(Relatorio relatorio, PastaDeTeste pasta, JObject antes, string descricao, string esperado)
        {
            string mudou = Diferencas.Listar(antes, pasta.Ler());
            relatorio.Conferir(descricao, mudou == esperado, mudou == esperado ? null : "mudou: " + mudou);
        }

        private static void ConferirSoHorario(Relatorio relatorio, PastaDeTeste pasta, JObject antes, int id)
        {
            string mudou = Diferencas.Listar(antes, pasta.Ler());
            relatorio.Conferir("so o horario " + id + " muda",
                mudou != string.Empty && mudou.Split(' ').All(lugar => lugar.Split('-')[0] == id.ToString()), "mudou: " + mudou);
        }

        private static int ContarDias(AppAberto app, int id, string elemento, ToggleState estado)
        {
            return NomesDosDias.Count(dia => app.Estado(dia + "-" + id + "-" + elemento) == estado);
        }
    }
}
