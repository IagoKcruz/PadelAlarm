using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Posicoes da matriz, todas proporcionais a altura da fonte para acompanhar o DPI.</summary>
    internal sealed class GeometriaDaMatriz
    {
        private const float AlturaDaFonteBase = 15F;
        private const int AlturaDaCelula = 66;
        private const int AlturaDaFaixa = 18;

        // Margem da celula, caixa e o espaco dela ate o texto.
        private const int LarguraDaCaixa = 27;
        private const int LarguraDoRotuloPadrao = 50;
        private const int LarguraDoCadeado = 40;
        private const int LarguraDoMenu = 16;

        private readonly float _escala;
        private readonly int _larguraUtil;
        private readonly int _deslocamento;
        private readonly IReadOnlyList<bool> _linhasComFaixa;
        private readonly int _larguraDosCheckBoxes;

        /// <param name="linhasComFaixa">Linhas mais altas, com a faixa do horario proprio. Null se nao houver.</param>
        /// <param name="larguraDoRotulo">Do maior texto de checkbox: a largura da letra nao segue a altura em todo DPI.</param>
        public GeometriaDaMatriz(
            int alturaDaFonte,
            int larguraUtil,
            int deslocamento,
            IReadOnlyList<bool> linhasComFaixa = null,
            int? larguraDoRotulo = null)
        {
            _escala = alturaDaFonte / AlturaDaFonteBase;
            _larguraUtil = larguraUtil;
            _deslocamento = deslocamento;
            _linhasComFaixa = linhasComFaixa ?? Array.Empty<bool>();
            _larguraDosCheckBoxes = Escalar(LarguraDaCaixa) + (larguraDoRotulo ?? Escalar(LarguraDoRotuloPadrao));
        }

        public int AlturaDoCabecalho
        {
            get { return Escalar(86); }
        }

        /// <summary>De uma linha sem faixa.</summary>
        public int AlturaDaLinha
        {
            get { return Escalar(AlturaDaCelula); }
        }

        public int LarguraDosHorarios
        {
            get { return Escalar(94); }
        }

        /// <summary>
        /// Sem espaco para o cadeado e os 3 pontinhos lado a lado: eles ficam um sobre o outro e o cadeado perde a
        /// legenda.
        /// </summary>
        public bool Estreita
        {
            get
            {
                int celula = (_larguraUtil - LarguraDosHorarios) / Calendario.DiasDaSemana.Count;
                return celula < _larguraDosCheckBoxes + Escalar(LarguraDoCadeado + LarguraDoMenu + 3);
            }
        }

        public int Escalar(float medida)
        {
            return (int)Math.Round(medida * _escala);
        }

        public int ObterAlturaTotal(int linhas)
        {
            return ObterTopo(linhas) - ObterTopo(0);
        }

        public Rectangle ObterCabecalho(DiaDaSemana dia)
        {
            int esquerda = ObterEsquerdaDoDia((int)dia - 1);
            return new Rectangle(esquerda, 0, ObterEsquerdaDoDia((int)dia) - esquerda, AlturaDoCabecalho);
        }

        public Rectangle ObterNomeDoDia(DiaDaSemana dia)
        {
            Rectangle cabecalho = ObterCabecalho(dia);
            return new Rectangle(cabecalho.X + Escalar(3), Escalar(2), cabecalho.Width - Escalar(6), Escalar(21));
        }

        /// <param name="elemento">Dia, Manha ou Tarde.</param>
        public Rectangle ObterBotaoDoCabecalho(DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            Rectangle nome = ObterNomeDoDia(dia);
            int altura = Escalar(20);
            return new Rectangle(
                nome.X, nome.Bottom + ((elemento - ElementoDaMatriz.Dia) * altura), nome.Width, altura - Escalar(2));
        }

        public Rectangle ObterHorario(int linha)
        {
            return new Rectangle(0, ObterTopo(linha), LarguraDosHorarios, ObterAltura(linha));
        }

        public Rectangle ObterCelula(int linha, DiaDaSemana dia)
        {
            Rectangle cabecalho = ObterCabecalho(dia);
            return new Rectangle(cabecalho.X, ObterTopo(linha), cabecalho.Width, ObterAltura(linha));
        }

        /// <summary>Parte pintada da celula, com respiro em volta.</summary>
        public Rectangle ObterFundoDaCelula(int linha, DiaDaSemana dia)
        {
            return Rectangle.Inflate(ObterCelula(linha, dia), -Escalar(2), -Escalar(2));
        }

        /// <summary>Topo da celula com o horario proprio do dia. Vazio nas linhas sem faixa.</summary>
        public Rectangle ObterFaixa(int linha, DiaDaSemana dia)
        {
            Rectangle fundo = ObterFundoDaCelula(linha, dia);
            int altura = PossuiFaixa(linha) ? Escalar(AlturaDaFaixa) - Escalar(2) : 0;
            return new Rectangle(fundo.X, fundo.Y, fundo.Width, altura);
        }

        /// <summary>Faixa com todos os dias da linha.</summary>
        public Rectangle ObterSemana(int linha)
        {
            return new Rectangle(
                LarguraDosHorarios, ObterTopo(linha), _larguraUtil - LarguraDosHorarios, ObterAltura(linha));
        }

        public Rectangle ObterMenu(int linha, DiaDaSemana dia)
        {
            Rectangle area = ObterMiolo(linha, dia);
            if (Estreita)
            {
                int esquerda = area.X + _larguraDosCheckBoxes;
                return new Rectangle(
                    esquerda, area.Y + Escalar(4), area.Right - esquerda - Escalar(3), Escalar(24));
            }

            int largura = Escalar(LarguraDoMenu);
            return new Rectangle(
                area.Right - largura - Escalar(3), area.Y + Escalar(12), largura, area.Height - Escalar(24));
        }

        public Rectangle ObterCadeado(int linha, DiaDaSemana dia)
        {
            Rectangle area = ObterMiolo(linha, dia);
            Rectangle menu = ObterMenu(linha, dia);
            if (Estreita)
            {
                return Rectangle.FromLTRB(menu.X, menu.Bottom, menu.Right, area.Bottom - Escalar(4));
            }

            int largura = Escalar(LarguraDoCadeado);
            return new Rectangle(menu.X - largura, area.Y, largura, area.Height);
        }

        /// <param name="elemento">TodosOsBips, BipFinal ou BipPreFinal.</param>
        public Rectangle ObterCheckBox(int linha, DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            Rectangle area = ObterMiolo(linha, dia);
            int posicao = elemento - ElementoDaMatriz.TodosOsBips;
            int altura = Escalar(18);
            int esquerda = area.X + Escalar(6);
            return new Rectangle(
                esquerda,
                area.Y + Escalar(6) + (posicao * altura),
                ObterCadeado(linha, dia).X - esquerda,
                altura);
        }

        public Rectangle Obter(AlvoDaMatriz alvo)
        {
            switch (alvo.Elemento)
            {
                case ElementoDaMatriz.Dia:
                case ElementoDaMatriz.Manha:
                case ElementoDaMatriz.Tarde:
                    return ObterBotaoDoCabecalho(alvo.Dia.Value, alvo.Elemento);
                case ElementoDaMatriz.Horario:
                    return ObterHorario(alvo.Linha);
                case ElementoDaMatriz.Cadeado:
                    return ObterCadeado(alvo.Linha, alvo.Dia.Value);
                case ElementoDaMatriz.Menu:
                    return ObterMenu(alvo.Linha, alvo.Dia.Value);
                default:
                    return ObterCheckBox(alvo.Linha, alvo.Dia.Value, alvo.Elemento);
            }
        }

        /// <summary>A celula sem a faixa: a parte igual em todas.</summary>
        private Rectangle ObterMiolo(int linha, DiaDaSemana dia)
        {
            Rectangle celula = ObterCelula(linha, dia);
            int altura = AlturaDaLinha;
            return new Rectangle(celula.X, celula.Bottom - altura, celula.Width, altura);
        }

        private bool PossuiFaixa(int linha)
        {
            return linha < _linhasComFaixa.Count && _linhasComFaixa[linha];
        }

        private int ObterAltura(int linha)
        {
            return AlturaDaLinha + (PossuiFaixa(linha) ? Escalar(AlturaDaFaixa) : 0);
        }

        private int ObterTopo(int linha)
        {
            int faixas = _linhasComFaixa.Take(linha).Count(possui => possui);
            return AlturaDoCabecalho + (linha * AlturaDaLinha) + (faixas * Escalar(AlturaDaFaixa)) - _deslocamento;
        }

        private int ObterEsquerdaDoDia(int indice)
        {
            int largura = _larguraUtil - LarguraDosHorarios;
            return LarguraDosHorarios + (largura * indice / Calendario.DiasDaSemana.Count);
        }
    }
}
