using System;
using System.Collections.Generic;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// O que a matriz esta mostrando e a situacao de cada parte. Nao muda: cada Mostrar cria outro, e o cabecalho e
    /// calculado ali, uma vez.
    /// </summary>
    internal sealed class ConteudoDaMatriz
    {
        public static readonly ConteudoDaMatriz Vazio =
            new ConteudoDaMatriz(Array.Empty<LinhaDaMatriz>(), default(DiaDaSemana), null);

        public ConteudoDaMatriz(IReadOnlyList<LinhaDaMatriz> linhas, DiaDaSemana hoje, HorarioNaData atual)
        {
            Linhas = linhas;
            Cabecalho = new EstadosDoCabecalho(linhas);
            Hoje = hoje;
            Atual = atual;
        }

        public IReadOnlyList<LinhaDaMatriz> Linhas { get; }

        public EstadosDoCabecalho Cabecalho { get; }

        public DiaDaSemana Hoje { get; }

        /// <summary>O horario em andamento, ou null no intervalo entre horarios.</summary>
        public HorarioNaData Atual { get; }

        public bool EstaEmAndamento(int linha)
        {
            return Atual != null && Linhas[linha].Horario.Id == Atual.HorarioId;
        }

        public LinhaDaMatriz ObterLinha(AlvoDaMatriz alvo)
        {
            return Linhas[alvo.Linha];
        }

        public CheckState ObterMarcacao(AlvoDaMatriz alvo)
        {
            if (alvo.EhDoCabecalho)
            {
                return Cabecalho.EstaDesativado(alvo.Dia.Value, alvo.Elemento) ? CheckState.Checked : CheckState.Unchecked;
            }

            EstadoDaCelula estado = ObterLinha(alvo).Estados[alvo.Dia.Value];
            if (alvo.Elemento == ElementoDaMatriz.Cadeado)
            {
                return estado.CadeadoFechado ? CheckState.Checked : CheckState.Unchecked;
            }

            return MarcacaoDaCelula.Obter(alvo.Elemento, estado.Configuracao);
        }
    }
}
