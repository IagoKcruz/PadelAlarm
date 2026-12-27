using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>O que esta embaixo do mouse. Linha -1 no cabecalho; dia null no menu do horario.</summary>
    internal sealed class AlvoDaMatriz
    {
        public AlvoDaMatriz(ElementoDaMatriz elemento, int linha, DiaDaSemana? dia)
        {
            Elemento = elemento;
            Linha = linha;
            Dia = dia;
        }

        public ElementoDaMatriz Elemento { get; }

        public int Linha { get; }

        public DiaDaSemana? Dia { get; }

        public bool EhIgual(AlvoDaMatriz outro)
        {
            return outro != null && Elemento == outro.Elemento && Linha == outro.Linha && Dia == outro.Dia;
        }
    }
}
