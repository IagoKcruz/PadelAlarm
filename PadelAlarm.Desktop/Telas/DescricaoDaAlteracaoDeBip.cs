using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Conta, antes de salvar, o que o dialogo do bip vai aplicar e onde.</summary>
    internal static class DescricaoDaAlteracaoDeBip
    {
        public static string DescreverMudancas(AlteracaoDeBip alteracao)
        {
            List<string> mudancas = new List<string>();
            if (alteracao.FinalLigado.HasValue)
            {
                mudancas.Add(alteracao.FinalLigado.Value ? Textos.MudancaFinalLigado : Textos.MudancaFinalDesligado);
            }

            if (alteracao.PreFinalLigado.HasValue)
            {
                mudancas.Add(alteracao.PreFinalLigado.Value
                    ? Textos.MudancaPreFinalLigado
                    : Textos.MudancaPreFinalDesligado);
            }

            if (alteracao.MinutosPreFinal.HasValue)
            {
                mudancas.Add(alteracao.MinutosPreFinal == 1
                    ? Textos.MudancaUmMinuto
                    : Modelo.Preencher(Textos.MudancaMinutos, alteracao.MinutosPreFinal));
            }

            if (mudancas.Count == 0)
            {
                return Textos.MudancaNenhuma;
            }

            string lista = mudancas.Count == 1
                ? mudancas[0]
                : Modelo.Preencher(
                    Textos.MudancasComAUltima, string.Join(", ", mudancas.Take(mudancas.Count - 1)), mudancas.Last());
            return Modelo.Preencher(mudancas.Count == 3 ? Textos.VaiAplicarTudo : Textos.VaiAplicarParte, lista);
        }

        /// <summary>O que fica de fora do escopo por causa do cadeado, antes de salvar; vazio se nada ficar.</summary>
        public static string DescreverTravadas(ResultadoDoLote previsto)
        {
            if (previsto.TudoTravado)
            {
                return Textos.TudoTravadoNadaMudara;
            }

            if (previsto.Travadas == 0)
            {
                return string.Empty;
            }

            return previsto.Travadas == 1
                ? Textos.UmaTravadaNaoMudara
                : Modelo.Preencher(Textos.TravadasNaoMudarao, previsto.Travadas);
        }

        /// <summary>O resultado de uma acao ja feita, com quantas celulas o cadeado deixou de fora.</summary>
        public static string AcrescentarTravadas(string resultado, ResultadoDoLote feito)
        {
            if (feito.Travadas == 0)
            {
                return resultado;
            }

            return resultado + " " + (feito.Travadas == 1
                ? Textos.UmaTravadaNaoMudou
                : Modelo.Preencher(Textos.TravadasNaoMudaram, feito.Travadas));
        }

        public static string DescreverOnde(AlteracaoDeBip alteracao, Horario molde, EstadoDaCelula celula, DiaDaSemana dia)
        {
            if (alteracao.AplicarEmTodaAGrade)
            {
                return Textos.OndeEmTodaAGrade;
            }

            if (alteracao.AplicarEmTodosOsDias)
            {
                return Modelo.Preencher(Textos.OndeNaLinha, molde);
            }

            List<string> frases = new List<string>
            {
                Modelo.Preencher(Textos.OndeSoNaCelula, NomesDeDias.ObterComPreposicao(dia), celula.Horario)
            };
            if (alteracao.FinalLigado.HasValue || alteracao.PreFinalLigado.HasValue)
            {
                frases.Add(Textos.DuracaoComCadeadoAberto);
            }

            if (alteracao.MinutosPreFinal.HasValue)
            {
                frases.Add(Textos.DuracaoDosMinutos);
            }

            return string.Join(" ", frases);
        }
    }
}
