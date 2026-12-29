using System;
using System.IO;
using System.Linq;
using System.Windows.Automation;

namespace PadelAlarm.UiTests
{
    /// <summary>Abertura e Modo Edicao desligado: nada pode mudar, por clique ou por UI Automation.</summary>
    internal static class RoteiroTravado
    {
        private static readonly string[] DaGrade =
        {
            "Segunda-1-TodosOsBips", "Segunda-1-BipFinal", "Segunda-1-BipPreFinal", "Segunda-1-Cadeado",
            "Segunda-1-Menu", "Segunda-Dia", "Segunda-Manha", "Segunda-Tarde", "PausarOuRetomarOsBips"
        };

        private static readonly string[] DoCadastro =
        {
            "AdicionarHorario", "ConfigurarParaOsDiasDaSemana", "Alterar-1", "VoltarAoPadraoGlobal-1", "Remover-1"
        };

        private static readonly string[] DaConfiguracao =
        {
            "TocarOBipPreFinal", "TocarOBipFinal", "SomDoPreFinal", "SomDoFinal", "SaidaDaMusica", "SaidaDosBips",
            "TestarSomDoPreFinal", "TestarSomDoFinal", "AdicionarSom", "ProcurarSonsESaidasDeNovo"
        };

        public static void ExecutarGrade(PastaDeTeste pasta, Relatorio relatorio)
        {
            Executar(pasta, relatorio, app =>
            {
                ConferirAbas(app, relatorio);
                Tentar(app, pasta, relatorio, "Grade", DaGrade);
                Tentar(app, pasta, relatorio, "CadastroDeHorarios", DoCadastro);
            });
        }

        public static void ExecutarConfiguracao(PastaDeTeste pasta, Relatorio relatorio)
        {
            Executar(pasta, relatorio, app =>
            {
                byte[] original = File.ReadAllBytes(pasta.Configuracao);
                Tentar(app, pasta, relatorio, "ConfiguracaoGeral", DaConfiguracao);
                relatorio.Conferir("minutos e volume sao somente leitura",
                    app.NumeroTravado("MinutosDoPreFinal") && app.NumeroTravado("VolumeDaMusica"));
                app.Apertar("SomDoFinal", Tecla.Baixo);
                app.Apertar("SaidaDosBips", Tecla.Baixo);
                app.Apertar("MinutosDoPreFinal", Tecla.Cima);

                // Mais que a espera da gravacao adiada dos minutos.
                System.Threading.Thread.Sleep(1700);
                relatorio.Conferir("setas do teclado nas listas e nos minutos nao mudam",
                    app.LerNumero("MinutosDoPreFinal") == 10 && File.ReadAllBytes(pasta.Configuracao).SequenceEqual(original));
            });
        }

        private static void Executar(PastaDeTeste pasta, Relatorio relatorio, Action<AppAberto> roteiro)
        {
            pasta.Gravar(PastaDeTeste.CriarConfiguracao("06:00-07:15", "12:00-13:15"));
            byte[] original = File.ReadAllBytes(pasta.Configuracao);
            using (AppAberto app = new AppAberto(pasta))
            {
                relatorio.Titulo("Abertura");
                relatorio.Conferir("a janela abre", app.Abriu);
                relatorio.Conferir("nenhuma falha no log", !pasta.LerLog().Contains("FALHA"), pasta.LerLog());
                relatorio.Conferir("Modo Edicao desligado", app.Estado("ModoEdicao") == ToggleState.Off);
                relatorio.Conferir("config.json ja na versao atual nao e regravado ao abrir",
                    File.ReadAllBytes(pasta.Configuracao).SequenceEqual(original));

                roteiro(app);
                relatorio.Conferir("segue rodando, sem pausa", app.Nome("EstadoDosBips") == "Rodando", app.Nome("EstadoDosBips"));
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
                relatorio.Conferir("config.json identico depois de encerrar",
                    File.ReadAllBytes(pasta.Configuracao).SequenceEqual(original));
            }
        }

        private static void ConferirAbas(AppAberto app, Relatorio relatorio)
        {
            relatorio.Titulo("Abas");
            ConferirAba(app, relatorio, "CadastroDeHorarios", "AdicionarHorario");
            ConferirAba(app, relatorio, "ConfiguracaoGeral", "VolumeDaMusica");
            ConferirAba(app, relatorio, "RegistroDeBips", "SituacaoDoRegistro");
            app.AbrirAba("Regras");
            relatorio.Conferir("aba Regras", Espera.Ate(() => app.ProcurarPorNome("Cadeado fechado") != null));
            relatorio.Conferir("AutomationId \"ModoEdicao\" e unico na aba Regras", app.Contar("ModoEdicao") == 1);
            ConferirAba(app, relatorio, "Grade", "Segunda-1-Menu");
            relatorio.Conferir("a grade nao tem mais os botoes de cadastro",
                !app.Existe("AdicionarHorario") && !app.Existe("ConfigurarParaOsDiasDaSemana"));
        }

        private static void ConferirAba(AppAberto app, Relatorio relatorio, string aba, string conteudo)
        {
            app.Acionar(aba);
            relatorio.Conferir("aba " + aba, Espera.Ate(() => app.Existe(conteudo)));
        }

        private static void Tentar(
            AppAberto app, PastaDeTeste pasta, Relatorio relatorio, string aba, string[] alvos)
        {
            relatorio.Titulo("Modo Edicao desligado: " + aba);
            byte[] original = File.ReadAllBytes(pasta.Configuracao);
            app.AbrirAba(aba);
            foreach (string alvo in alvos)
            {
                object antes = LerEstado(app, alvo);
                app.Clicar(alvo);
                System.Threading.Thread.Sleep(120);
                string mudou = Descrever(app, pasta, original, antes, alvo, "clique");
                if (app.Esperar(alvo).Current.ControlType != ControlType.ComboBox)
                {
                    app.Acionar(alvo);
                    System.Threading.Thread.Sleep(120);
                    mudou += Descrever(app, pasta, original, antes, alvo, "UI Automation");
                }

                relatorio.Conferir("travado: " + alvo, mudou == string.Empty, mudou);
            }
        }

        private static object LerEstado(AppAberto app, string alvo)
        {
            return app.Esperar(alvo).TryGetCurrentPattern(TogglePattern.Pattern, out object alternar)
                ? ((TogglePattern)alternar).Current.ToggleState
                : (object)app.Nome(alvo);
        }

        private static string Descrever(
            AppAberto app, PastaDeTeste pasta, byte[] original, object antes, string alvo, string meio)
        {
            // Uma janela so: nenhum menu, dialogo ou lista abriu.
            string mudou = (app.Janelas.Count == 1
                    ? string.Empty
                    : "janelas: " + string.Join(" | ", app.Janelas.Select(Nativo.Descrever)) + "; ")
                + (File.ReadAllBytes(pasta.Configuracao).SequenceEqual(original) ? string.Empty : "config.json mudou; ")
                + (Equals(antes, LerEstado(app, alvo)) ? string.Empty : "estado mudou; ");
            return mudou == string.Empty ? mudou : meio + ": " + mudou;
        }
    }
}
