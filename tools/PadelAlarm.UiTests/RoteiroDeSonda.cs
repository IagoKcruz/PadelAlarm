using System;
using System.Windows.Automation;

namespace PadelAlarm.UiTests
{
    /// <summary>Lista tudo o que o UI Automation enxerga. Serve para escrever ou consertar os outros roteiros.</summary>
    internal static class RoteiroDeSonda
    {
        private static readonly string[] Abas =
            { "Grade", "CadastroDeHorarios", "ConfiguracaoGeral", "RegistroDeBips", "Regras" };

        public static void Executar(PastaDeTeste pasta, Relatorio relatorio)
        {
            pasta.Gravar(PastaDeTeste.CriarConfiguracao("06:00-07:15", "12:00-13:15"));
            using (AppAberto app = new AppAberto(pasta))
            {
                foreach (string aba in Abas)
                {
                    Console.WriteLine("### " + aba);
                    app.AbrirAba(aba);
                    Listar(AutomationElement.FromHandle(app.Janela), 0);
                }

                relatorio.Conferir("encerra pela bandeja", app.Desligar());
            }
        }

        private static void Listar(AutomationElement pai, int nivel)
        {
            foreach (AutomationElement filho in pai.FindAll(TreeScope.Children, Condition.TrueCondition))
            {
                AutomationElement.AutomationElementInformation dados = filho.Current;
                Console.WriteLine(new string(' ', nivel * 2) + dados.ControlType.ProgrammaticName.Substring(12)
                    + " #" + dados.AutomationId + " \"" + dados.Name + "\"");
                Listar(filho, nivel + 1);
            }
        }
    }
}
