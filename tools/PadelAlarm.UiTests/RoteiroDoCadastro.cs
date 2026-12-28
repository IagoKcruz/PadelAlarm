using System;
using System.Linq;
using System.Windows.Automation;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Aba Cadastro de horarios: adicionar, recusar sobreposicao, replicar, alterar e remover.</summary>
    internal static class RoteiroDoCadastro
    {
        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            pasta.Gravar(PastaDeTeste.CriarConfiguracao("06:00-07:15", "07:15-08:30"));
            using (AppAberto app = new AppAberto(pasta))
            {
                app.LigarEdicao();
                app.AbrirAba("CadastroDeHorarios");

                relatorio.Titulo("Adicionar");
                app.Acionar("AdicionarHorario");
                app.Esperar("Concluir");
                app.CapturarDialogo("SituacaoDoPeriodo", "dialogo-adicionar-horario");
                app.Acionar("Adicionar");
                relatorio.Conferir("sugere e grava 08:30-09:45",
                    Espera.Ate(() => pasta.Ler()["horarios"].Count() == 3) && (string)pasta.LerHorario(3)["inicio"] == "08:30"
                        && (string)pasta.LerHorario(3)["fim"] == "09:45");
                JObject antes = pasta.Ler();
                app.MudarHora("Inicio", Tecla.Baixo);
                relatorio.Conferir("08:45 em cima de 08:30-09:45 e recusado",
                    Espera.Ate(() => !app.Esperar("Adicionar").Current.IsEnabled), app.Nome("SituacaoDoPeriodo"));
                app.CapturarDialogo("SituacaoDoPeriodo", "dialogo-adicionar-sobreposto");
                app.Acionar("Concluir");
                app.EsperarSumir("Concluir");
                relatorio.Conferir("a recusa nao grava", Diferencas.Listar(antes, pasta.Ler()) == string.Empty);

                relatorio.Titulo("Configurar para os dias da semana");
                relatorio.Conferir("o horario novo ainda nao tem dias", !pasta.LerHorario(3)["dias"].Any());
                relatorio.Nota(app.Nome("Dias-3"));
                app.Capturar("cadastro-falta-replicar");
                app.Acionar("ConfigurarParaOsDiasDaSemana");
                relatorio.Conferir("replica para os 7 dias", Espera.Ate(() => pasta.LerHorario(3)["dias"].Count() == 7));

                relatorio.Titulo("Alterar e remover");
                app.Acionar("Alterar-3");
                app.Esperar("Salvar");
                app.MudarHora("Fim", Tecla.Cima);
                app.Acionar("Salvar");
                app.EsperarSumir("Salvar");
                relatorio.Conferir("altera o molde para 08:30-10:45", (string)pasta.LerHorario(3)["fim"] == "10:45");
                app.Acionar("Remover-3");
                relatorio.Conferir("remover pergunta antes", app.FecharMensagem("Cancelar", "mensagem-remover") != null);
                relatorio.Conferir("cancelar mantem", pasta.Ler()["horarios"].Count() == 3);
                app.Acionar("Remover-3");
                app.FecharMensagem("Remover");
                relatorio.Conferir("remove", Espera.Ate(() => pasta.Ler()["horarios"].Count() == 2));
                relatorio.Conferir("a linha some da tela", app.EsperarSumir("Alterar-3"));
                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }
        }
    }
}
