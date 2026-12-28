using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Uma parte da matriz. Linha -1 nos botoes do cabecalho; dia null no rotulo do horario.</summary>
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

        public bool EhDoCabecalho
        {
            get { return Linha < 0; }
        }

        public bool EhCheckBox
        {
            get { return Elemento >= ElementoDaMatriz.TodosOsBips && Elemento <= ElementoDaMatriz.BipPreFinal; }
        }

        public bool EhIgual(AlvoDaMatriz outro)
        {
            return outro != null && Elemento == outro.Elemento && Linha == outro.Linha && Dia == outro.Dia;
        }
    }
}
