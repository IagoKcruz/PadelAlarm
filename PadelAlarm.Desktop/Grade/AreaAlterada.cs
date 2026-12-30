using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Que pedaco da grade precisa ser pintado de novo depois de uma mudanca. Tudo o que PintorDaMatriz,
    /// PintorDaCelula e PintorDoCabecalho desenham tem de ser comparado aqui: um campo esquecido deixa a celula velha na
    /// tela.
    /// </summary>
    internal static class AreaAlterada
    {
        /// <summary>
        /// Se a mudanca alcanca a matriz inteira: virou o dia, outro horario ficou em andamento ou as linhas nao estao
        /// mais no mesmo lugar.
        /// </summary>
        public static bool MudaTudo(ConteudoDaMatriz antes, ConteudoDaMatriz depois)
        {
            return depois.Hoje != antes.Hoje
                || depois.Atual?.HorarioId != antes.Atual?.HorarioId
                || depois.Atual?.Dia != antes.Atual?.Dia
                || !TemAsMesmasLinhas(antes.Linhas, depois.Linhas);
        }

        /// <summary>Se cada linha continua no mesmo lugar e com a mesma altura. Se nao, so pintando tudo.</summary>
        public static bool TemAsMesmasLinhas(IReadOnlyList<LinhaDaMatriz> antes, IReadOnlyList<LinhaDaMatriz> depois)
        {
            return antes.Count == depois.Count
                && antes.Zip(depois, (antiga, nova) => antiga.Horario.Id == nova.Horario.Id
                    && antiga.PossuiHorarioProprio == nova.PossuiHorarioProprio).All(igual => igual);
        }

        /// <summary>Um retangulo que junta tudo o que mudou na parte visivel, ou vazio.</summary>
        /// <param name="antes">Com as mesmas linhas de depois: ver TemAsMesmasLinhas.</param>
        public static Rectangle Obter(
            IReadOnlyList<LinhaDaMatriz> antes,
            IReadOnlyList<LinhaDaMatriz> depois,
            GeometriaDaMatriz geometria,
            int alturaVisivel)
        {
            // O que passa por baixo do cabecalho nao aparece.
            Rectangle visivel = Rectangle.FromLTRB(
                0, geometria.AlturaDoCabecalho, geometria.LarguraUtil, alturaVisivel);
            Rectangle area = Rectangle.Empty;
            for (int linha = 0; linha < depois.Count; linha++)
            {
                foreach (Rectangle parte in ObterDaLinha(antes[linha], depois[linha], geometria, linha))
                {
                    // Encostado no cabecalho o que sobra tem altura zero, e isso o IsEmpty nao considera vazio.
                    Rectangle aparece = Rectangle.Intersect(parte, visivel);
                    area = aparece.Width > 0 && aparece.Height > 0 ? Juntar(area, aparece) : area;
                }
            }

            return area;
        }

        /// <summary>Dias em que algum botao do cabecalho mudou.</summary>
        public static Rectangle Obter(EstadosDoCabecalho antes, EstadosDoCabecalho depois, GeometriaDaMatriz geometria)
        {
            return Calendario.DiasDaSemana
                .Where(dia => BotaoDoCabecalho.Todos.Any(elemento =>
                    antes.EstaDesativado(dia, elemento) != depois.EstaDesativado(dia, elemento)))
                .Select(geometria.ObterCabecalho)
                .Aggregate(Rectangle.Empty, Juntar);
        }

        /// <summary>Como Rectangle.Union, que contaria um retangulo vazio como o ponto 0,0.</summary>
        public static Rectangle Juntar(Rectangle uma, Rectangle outra)
        {
            if (uma.IsEmpty)
            {
                return outra;
            }

            return outra.IsEmpty ? uma : Rectangle.Union(uma, outra);
        }

        private static IEnumerable<Rectangle> ObterDaLinha(
            LinhaDaMatriz antes,
            LinhaDaMatriz depois,
            GeometriaDaMatriz geometria,
            int linha)
        {
            if (MudouOPeriodo(antes.Horario, depois.Horario))
            {
                yield return geometria.ObterHorario(linha);
            }

            if (antes.NaoToca != depois.NaoToca)
            {
                yield return geometria.ObterSemana(linha);
                yield break;
            }

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana
                .Where(dia => MudouACelula(antes.Estados[dia], depois.Estados[dia])))
            {
                yield return geometria.ObterCelula(linha, dia);
            }
        }

        /// <summary>Sem excecao, os dois campos dela dao null: ganhar ou perder a faixa tambem conta como mudanca.</summary>
        private static bool MudouACelula(EstadoDaCelula antes, EstadoDaCelula depois)
        {
            if (antes == null || depois == null)
            {
                return !ReferenceEquals(antes, depois);
            }

            return antes.CadeadoFechado != depois.CadeadoFechado
                || antes.PossuiAlteracao != depois.PossuiAlteracao
                || antes.Configuracao.FinalLigado != depois.Configuracao.FinalLigado
                || antes.Configuracao.PreFinalLigado != depois.Configuracao.PreFinalLigado
                || antes.Configuracao.MinutosPreFinal != depois.Configuracao.MinutosPreFinal
                || antes.Excecao?.PossuiPeriodo != depois.Excecao?.PossuiPeriodo
                || antes.Excecao?.MinutosPreFinal != depois.Excecao?.MinutosPreFinal
                || MudouOPeriodo(antes.Horario, depois.Horario);
        }

        private static bool MudouOPeriodo(Horario antes, Horario depois)
        {
            return antes.Inicio != depois.Inicio || antes.Fim != depois.Fim;
        }
    }
}
