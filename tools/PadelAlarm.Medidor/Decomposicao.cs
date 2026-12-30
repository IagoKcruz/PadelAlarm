using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Medidor
{
    /// <summary>
    /// Em que parte de uma alteracao o tempo vai. Usa nomes de campos privados da versao base: em outra versao pode nao
    /// rodar, e nao faz parte da comparacao antes e depois.
    /// </summary>
    internal static class Decomposicao
    {
        private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static List<string> Executar()
        {
            List<string> linhas = new List<string> { "acao;parte;mediana_ms" };
            using (AppMedido app = new AppMedido(Cenario.Simples(), false))
            {
                AppMedido.Assentar();
                app.DefinirEdicao(true);
                EventHandler ouvinte = (EventHandler)Delegate.CreateDelegate(
                    typeof(EventHandler), app.Janela, app.Janela.GetType().GetMethod("AoAlterarConfiguracao", Privado));
                app.Configuracao.ConfiguracaoAlterada -= ouvinte;
                bool ligado = false;
                int horario = app.Configuracao.Atual.Grade.Horarios[3].Id;
                Decompor(app, linhas, "checkbox", () =>
                {
                    app.Grade.DefinirBipDaCelula(horario, DiaDaSemana.Terca, TipoBip.Final, ligado);
                    ligado = !ligado;
                });
                Decompor(app, linhas, "desativar dia", () =>
                {
                    ligado = !ligado;
                    if (ligado)
                    {
                        app.Grade.DesativarDia(DiaDaSemana.Sexta);
                    }
                    else
                    {
                        app.Grade.ReativarDia(DiaDaSemana.Sexta);
                    }
                });
                Decompor(app, linhas, "aplicar a todos", () =>
                {
                    ligado = !ligado;
                    app.Grade.AplicarBip(horario, DiaDaSemana.Terca, new AlteracaoDeBip(ligado, null, null, false, true));
                });
            }

            return linhas;
        }

        private static void Decompor(AppMedido app, List<string> linhas, string acao, Action servico)
        {
            Dictionary<string, Action> partes = new Dictionary<string, Action>
            {
                ["servico (regra e copia da grade)"] = servico,
                ["TelaDeGrade.Atualizar (montar dados, sem pintar)"] = () => AppMedido.Chamar(Campo(app, "_grade"), "Atualizar"),
                ["TelaDeCadastro.Atualizar (aba escondida)"] = () => AppMedido.Chamar(Campo(app, "_cadastro"), "Atualizar"),
                ["TelaDeConfiguracaoGlobal.Atualizar (aba escondida)"] = () => AppMedido.Chamar(Campo(app, "_configuracaoGlobal"), "Atualizar"),
                ["MostrarAvisos"] = () => AppMedido.Chamar(app.Janela, "MostrarAvisos"),
                ["AtualizarEstado"] = () => AppMedido.Chamar(app.Janela, "AtualizarEstado"),
                ["pintura (fila de mensagens)"] = AppMedido.Assentar
            };
            Dictionary<string, List<double>> tempos = partes.Keys.ToDictionary(nome => nome, nome => new List<double>());
            for (int volta = 0; volta < 60; volta++)
            {
                foreach (KeyValuePair<string, Action> parte in partes)
                {
                    Stopwatch relogio = Stopwatch.StartNew();
                    parte.Value();
                    if (volta >= 15)
                    {
                        tempos[parte.Key].Add(relogio.Elapsed.TotalMilliseconds);
                    }
                }
            }

            foreach (KeyValuePair<string, List<double>> parte in tempos)
            {
                List<double> ordenados = parte.Value.OrderBy(valor => valor).ToList();
                linhas.Add(acao + ";" + parte.Key + ";" + ordenados[ordenados.Count / 2].ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        private static object Campo(AppMedido app, string nome)
        {
            // Antes da divisao da JanelaPrincipal, as telas eram campos dela.
            object dono = app.Janela.GetType().GetField("_telas", Privado)?.GetValue(app.Janela) ?? app.Janela;
            return dono.GetType().GetField(nome, Privado).GetValue(dono);
        }
    }
}
