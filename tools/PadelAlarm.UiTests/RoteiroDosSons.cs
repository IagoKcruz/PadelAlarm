using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Automation;
using NAudio.MediaFoundation;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Aba Configuracao geral: som proprio aceito e recusado, padrao global e um teste de som.</summary>
    internal static class RoteiroDosSons
    {
        public static void ExecutarRecusas(PastaDeTeste pasta, Relatorio relatorio)
        {
            Abrir(pasta, app =>
            {
                foreach (string nome in new[] { "texto.wav", "texto.mp3", "longo.wav", "bits24.wav", "cortado.wav", "vazio.wav", "nota.txt" })
                {
                    Oferecer(app, Path.Combine(pasta.Entrada, nome));
                    string mensagem = app.FecharMensagem("OK", nome == "longo.wav" ? "mensagem-som-recusado" : null);
                    relatorio.Conferir("recusa " + nome,
                        mensagem != null && !File.Exists(Path.Combine(pasta.Caminho, "sons", nome)), mensagem);
                }

                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            });
        }

        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            Abrir(pasta, app =>
            {
                relatorio.Titulo("Arquivos aceitos");
                Aceitar(app, pasta, relatorio, "novo.wav", "novo.wav");
                app.Capturar("configuracao-som-adicionado");
                Aceitar(app, pasta, relatorio, "novo.mp3", "novo.mp3");

                relatorio.Titulo("Nome que ja existe");
                Oferecer(app, Path.Combine(pasta.Entrada, "novo.wav"));
                string pergunta = app.FecharMensagem("GuardarComoNovo2Wav", "mensagem-nome-existente");
                relatorio.Conferir("pergunta e guarda com outro nome",
                    pergunta != null && Espera.Ate(() => File.Exists(Path.Combine(pasta.Caminho, "sons", "novo (2).wav"))), pergunta);
                GeradorDeWav.Gravar(Path.Combine(pasta.Entrada, "novo.wav"), 0.6);
                Oferecer(app, Path.Combine(pasta.Entrada, "novo.wav"));
                app.FecharMensagem("Substituir");
                relatorio.Conferir("substitui", Espera.Ate(() => MesmoConteudo(pasta, "novo.wav")));
                relatorio.Conferir("nao sobra arquivo de trabalho em sons",
                    !Directory.EnumerateFiles(Path.Combine(pasta.Caminho, "sons"), "*", SearchOption.AllDirectories)
                        .Any(arquivo => arquivo.Contains(".entrada")));

                relatorio.Titulo("Padrao global");
                app.Apertar("SomDoFinal", Tecla.Baixo);
                relatorio.Conferir("seta escolhe o proximo som da lista",
                    Espera.Ate(() => (string)pasta.Ler()["padraoGlobal"]["somFinal"] != "gongo.wav"),
                    (string)pasta.Ler()["padraoGlobal"]["somFinal"]);
                app.Acionar("TocarOBipPreFinal");
                relatorio.Conferir("desliga o pre-final global", Espera.Ate(() => !(bool)pasta.Ler()["padraoGlobal"]["preFinalLigado"]));
                app.DefinirNumero("MinutosDoPreFinal", 12);
                relatorio.Conferir("minutos gravam sozinhos", Espera.Ate(() => (int)pasta.Ler()["padraoGlobal"]["minutosPreFinal"] == 12));
                app.AbrirAba("Grade");
                relatorio.Conferir("a grade segue o padrao global", app.Estado("Segunda-1-BipPreFinal") == ToggleState.Off);

                TestarSom(app, pasta, relatorio);
                string escolhido = (string)pasta.Ler()["padraoGlobal"]["somFinal"];
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
                using (AppAberto reaberto = new AppAberto(pasta))
                {
                    relatorio.Conferir("som escolhido continua depois de reabrir",
                        (string)pasta.Ler()["padraoGlobal"]["somFinal"] == escolhido
                            && File.Exists(Path.Combine(pasta.Caminho, "sons", escolhido)), escolhido);
                    relatorio.Conferir("encerra pela bandeja", reaberto.Desligar());
                }
            });
        }

        private static void Abrir(PastaDeTeste pasta, Action<AppAberto> roteiro)
        {
            CriarArquivos(pasta);
            pasta.Gravar(PastaDeTeste.CriarConfiguracao("06:00-07:15"));
            using (AppAberto app = new AppAberto(pasta))
            {
                app.LigarEdicao();
                app.AbrirAba("ConfiguracaoGeral");
                app.Esperar("AdicionarSom");
                roteiro(app);
            }
        }

        private static void TestarSom(AppAberto app, PastaDeTeste pasta, Relatorio relatorio)
        {
            relatorio.Titulo("Testar som");
            if (VolumeDoChrome.Ler() != null)
            {
                relatorio.Nota("pulado: o Chrome esta com audio aberto e o teste abaixaria a musica");
                return;
            }

            app.AbrirAba("ConfiguracaoGeral");
            app.Acionar("TestarSomDoFinal");
            bool tocou = Espera.Ate(() => !app.Esperar("TestarSomDoFinal").Current.IsEnabled, 1500);
            relatorio.Conferir("o botao trava enquanto toca e volta",
                tocou && Espera.Ate(() => app.Esperar("TestarSomDoFinal").Current.IsEnabled, 5000));
            relatorio.Conferir("sem mensagem de erro e sem falha no log",
                !app.Existe("TextoDaMensagem") && !pasta.LerLog().Contains("FALHA"), pasta.LerLog());
        }

        private static void Aceitar(AppAberto app, PastaDeTeste pasta, Relatorio relatorio, string origem, string destino)
        {
            Oferecer(app, Path.Combine(pasta.Entrada, origem));
            bool copiou = Espera.Ate(() => File.Exists(Path.Combine(pasta.Caminho, "sons", destino)));
            string mensagem = copiou ? null : app.FecharMensagem();
            relatorio.Conferir("aceita " + origem, copiou && MesmoConteudo(pasta, destino), mensagem);
            Espera.Ate(() => app.Existe("SituacaoDoSom") && app.Nome("SituacaoDoSom").Contains(destino));
            relatorio.Nota(app.Nome("SituacaoDoSom"));
        }

        private static bool MesmoConteudo(PastaDeTeste pasta, string nome)
        {
            return File.ReadAllBytes(Path.Combine(pasta.Caminho, "sons", nome))
                .SequenceEqual(File.ReadAllBytes(Path.Combine(pasta.Entrada, nome)));
        }

        /// <summary>Preenche o seletor de arquivos do Windows, que pertence ao processo do app.</summary>
        private static void Oferecer(AppAberto app, string arquivo)
        {
            Espera.Ate(() => app.Esperar("AdicionarSom").Current.IsEnabled);
            app.Acionar("AdicionarSom");
            AutomationElement campo = null;
            if (!Espera.Ate(() => (campo = LocalizarCampo(app)) != null, 10000))
            {
                throw new InvalidOperationException("O seletor de arquivos nao abriu.");
            }

            ((ValuePattern)campo.GetCurrentPattern(ValuePattern.Pattern)).SetValue(arquivo);
            IntPtr seletor = app.Janelas.First(janela => Nativo.ObterTitulo(janela) == "Adicionar som");
            Nativo.Confirmar(seletor);
            if (!Espera.Ate(() => app.Janelas.All(janela => Nativo.ObterTitulo(janela) != "Adicionar som"), 5000))
            {
                throw new InvalidOperationException("O seletor de arquivos nao aceitou " + arquivo);
            }
        }

        private static AutomationElement LocalizarCampo(AppAberto app)
        {
            IntPtr seletor = app.Janelas.FirstOrDefault(janela => Nativo.ObterTitulo(janela) == "Adicionar som");
            return seletor == IntPtr.Zero
                ? null
                : AutomationElement.FromHandle(seletor).FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "1148"),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)));
        }

        private static void CriarArquivos(PastaDeTeste pasta)
        {
            Func<string, string> em = nome => Path.Combine(pasta.Entrada, nome);
            GeradorDeWav.Gravar(em("novo.wav"), 0.4);
            GeradorDeWav.Gravar(em("longo.wav"), 31);
            GeradorDeWav.Gravar(em("bits24.wav"), 0.4, 24);
            GeradorDeWav.Gravar(em("cortado.wav"), 2);
            byte[] inteiro = File.ReadAllBytes(em("cortado.wav"));
            File.WriteAllBytes(em("cortado.wav"), inteiro.Take(inteiro.Length / 3).ToArray());
            File.WriteAllText(em("texto.wav"), "isto nao e um som, so foi renomeado para wav e tem mais de 44 bytes");
            File.WriteAllText(em("texto.mp3"), "isto nao e um som, so foi renomeado para mp3 e tem mais de 44 bytes");
            File.WriteAllText(em("nota.txt"), "nota");
            File.WriteAllBytes(em("vazio.wav"), new byte[0]);

            MediaFoundationApi.Startup();
            ISampleProvider som = new SignalGenerator(44100, 1) { Gain = 0.0002, Frequency = 440 }.Take(TimeSpan.FromSeconds(1));
            MediaFoundationEncoder.EncodeToMp3(new SampleToWaveProvider16(som), em("novo.mp3"), 128000);
        }
    }
}
