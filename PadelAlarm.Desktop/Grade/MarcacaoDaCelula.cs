using System.Collections.Generic;
using System.Windows.Forms;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Os 3 checkboxes da celula: marcado significa que o bip toca.</summary>
    internal static class MarcacaoDaCelula
    {
        /// <summary>De cima para baixo.</summary>
        internal static readonly IReadOnlyList<ElementoDaMatriz> CheckBoxes = new[]
        {
            ElementoDaMatriz.TodosOsBips,
            ElementoDaMatriz.BipFinal,
            ElementoDaMatriz.BipPreFinal
        };

        // Guardados aqui porque a grade pede os rotulos a cada pintura.
        private static readonly string RotuloFinal = Textos.CheckBoxFinal;
        private static readonly string RotuloPreFinal = Textos.CheckBoxPreFinal;
        private static readonly string RotuloTodos = Textos.CheckBoxTodos;

        public static CheckState Obter(ElementoDaMatriz elemento, ConfiguracaoBip configuracao)
        {
            switch (elemento)
            {
                case ElementoDaMatriz.BipFinal:
                    return configuracao.FinalLigado ? CheckState.Checked : CheckState.Unchecked;
                case ElementoDaMatriz.BipPreFinal:
                    return configuracao.PreFinalLigado ? CheckState.Checked : CheckState.Unchecked;
                default:
                    if (configuracao.FinalLigado != configuracao.PreFinalLigado)
                    {
                        return CheckState.Indeterminate;
                    }

                    return configuracao.FinalLigado ? CheckState.Checked : CheckState.Unchecked;
            }
        }

        /// <summary>Falso tambem no meio termo.</summary>
        public static bool EstaMarcado(ElementoDaMatriz elemento, ConfiguracaoBip configuracao)
        {
            return Obter(elemento, configuracao) == CheckState.Checked;
        }

        public static string ObterRotulo(ElementoDaMatriz elemento)
        {
            switch (elemento)
            {
                case ElementoDaMatriz.BipFinal:
                    return RotuloFinal;
                case ElementoDaMatriz.BipPreFinal:
                    return RotuloPreFinal;
                default:
                    return RotuloTodos;
            }
        }
    }
}
