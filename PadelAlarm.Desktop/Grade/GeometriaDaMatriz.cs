using System;
using System.Drawing;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Posicoes da matriz, todas proporcionais a altura da fonte para acompanhar o DPI.</summary>
    internal sealed class GeometriaDaMatriz
    {
        private const float AlturaDaFonteBase = 15F;

        private readonly float _escala;
        private readonly int _larguraUtil;
        private readonly int _deslocamento;

        public GeometriaDaMatriz(int alturaDaFonte, int larguraUtil, int deslocamento)
        {
            _escala = alturaDaFonte / AlturaDaFonteBase;
            _larguraUtil = larguraUtil;
            _deslocamento = deslocamento;
        }

        public int AlturaDoCabecalho
        {
            get { return Escalar(40); }
        }

        public int AlturaDaLinha
        {
            get { return Escalar(55); }
        }

        public int LarguraDosHorarios
        {
            get { return Escalar(150); }
        }

        public int Escalar(float medida)
        {
            return (int)Math.Round(medida * _escala);
        }

        public Rectangle ObterCabecalho(DiaDaSemana dia)
        {
            int esquerda = ObterEsquerdaDoDia((int)dia - 1);
            return new Rectangle(esquerda, 0, ObterEsquerdaDoDia((int)dia) - esquerda, AlturaDoCabecalho);
        }

        public Rectangle ObterHorario(int linha)
        {
            return new Rectangle(0, ObterTopo(linha), LarguraDosHorarios, AlturaDaLinha);
        }

        public Rectangle ObterCelula(int linha, DiaDaSemana dia)
        {
            Rectangle cabecalho = ObterCabecalho(dia);
            return new Rectangle(cabecalho.X, ObterTopo(linha), cabecalho.Width, AlturaDaLinha);
        }

        /// <summary>Faixa com todos os dias da linha.</summary>
        public Rectangle ObterSemana(int linha)
        {
            return new Rectangle(
                LarguraDosHorarios, ObterTopo(linha), _larguraUtil - LarguraDosHorarios, AlturaDaLinha);
        }

        public Rectangle ObterMenu(int linha)
        {
            Rectangle horario = ObterHorario(linha);
            int largura = Escalar(28);
            return new Rectangle(horario.Right - largura - Escalar(2), horario.Y + Escalar(9), largura, Escalar(38));
        }

        public Rectangle ObterCadeado(int linha, DiaDaSemana dia)
        {
            Rectangle celula = ObterCelula(linha, dia);
            int largura = Escalar(52);
            return new Rectangle(celula.Right - largura, celula.Y, largura, celula.Height);
        }

        /// <param name="elemento">TodosOsBips, BipFinal ou BipPreFinal.</param>
        public Rectangle ObterCheckBox(int linha, DiaDaSemana dia, ElementoDaMatriz elemento)
        {
            Rectangle celula = ObterCelula(linha, dia);
            int posicao = elemento - ElementoDaMatriz.TodosOsBips;
            int altura = Escalar(17);
            return new Rectangle(
                celula.X + Escalar(4),
                celula.Y + Escalar(2) + (posicao * altura),
                celula.Width - Escalar(56),
                altura);
        }

        private int ObterTopo(int linha)
        {
            return AlturaDoCabecalho + (linha * AlturaDaLinha) - _deslocamento;
        }

        private int ObterEsquerdaDoDia(int indice)
        {
            int largura = _larguraUtil - LarguraDosHorarios;
            return LarguraDosHorarios + (largura * indice / Calendario.DiasDaSemana.Count);
        }
    }
}
