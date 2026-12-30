using System;
using System.Drawing;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>A parte da matriz que esta sob o mouse: o que muda de cor por causa dela e a dica que aparece.</summary>
    internal sealed class RealceDaMatriz : IDisposable
    {
        private readonly Control _matriz;
        private readonly ToolTip _dica = new ToolTip { InitialDelay = 400, AutoPopDelay = 15000 };

        public RealceDaMatriz(Control matriz)
        {
            _matriz = matriz;
        }

        public AlvoDaMatriz Alvo { get; private set; }

        /// <summary>So o menu e os botoes do cabecalho mudam de cor com o mouse em cima, e so com a edicao ligada.</summary>
        public Rectangle ObterArea(GeometriaDaMatriz geometria, bool editavel)
        {
            return ObterArea(Alvo, geometria, editavel);
        }

        /// <returns>O que precisa ser pintado de novo, ou vazio.</returns>
        public Rectangle Mover(
            AlvoDaMatriz alvo,
            ConteudoDaMatriz conteudo,
            GeometriaDaMatriz geometria,
            bool editavel)
        {
            if (alvo == null ? Alvo == null : alvo.EhIgual(Alvo))
            {
                return Rectangle.Empty;
            }

            Rectangle area = AreaAlterada.Juntar(
                ObterArea(Alvo, geometria, editavel), ObterArea(alvo, geometria, editavel));
            Alvo = alvo;
            _dica.SetToolTip(_matriz, ObterDica(alvo, conteudo, editavel));
            return area;
        }

        /// <summary>Some com o realce sem pedir pintura: quem chama ja conta a area dele.</summary>
        public void Esquecer()
        {
            Alvo = null;
        }

        public void Dispose()
        {
            _dica.Dispose();
        }

        private static Rectangle ObterArea(AlvoDaMatriz alvo, GeometriaDaMatriz geometria, bool editavel)
        {
            bool possuiRealce = editavel
                && alvo != null
                && (alvo.EhDoCabecalho || alvo.Elemento == ElementoDaMatriz.Menu);
            return possuiRealce ? geometria.Obter(alvo) : Rectangle.Empty;
        }

        private static string ObterDica(AlvoDaMatriz alvo, ConteudoDaMatriz conteudo, bool editavel)
        {
            if (alvo == null)
            {
                return null;
            }

            string situacao = alvo.EhDoCabecalho
                ? string.Empty
                : TextoDaCelula.Descrever(conteudo.ObterLinha(alvo).Estados[alvo.Dia.Value]) + "\n";
            return situacao + (editavel ? ObterDicaDaAcao(alvo, conteudo) : Textos.DicaLigarModoEdicao);
        }

        private static string ObterDicaDaAcao(AlvoDaMatriz alvo, ConteudoDaMatriz conteudo)
        {
            switch (alvo.Elemento)
            {
                case ElementoDaMatriz.Dia:
                case ElementoDaMatriz.Manha:
                case ElementoDaMatriz.Tarde:
                    return ObterDicaDoCabecalho(alvo, conteudo);
                case ElementoDaMatriz.Menu:
                    return Textos.DicaMenuDaCelula;
                case ElementoDaMatriz.Cadeado:
                    return conteudo.ObterMarcacao(alvo) == CheckState.Checked
                        ? Textos.DicaCadeadoFechado
                        : Textos.DicaCadeadoAberto;
                default:
                    return Textos.DicaCheckBox;
            }
        }

        private static string ObterDicaDoCabecalho(AlvoDaMatriz alvo, ConteudoDaMatriz conteudo)
        {
            bool desativado = conteudo.ObterMarcacao(alvo) == CheckState.Checked;
            switch (alvo.Elemento)
            {
                case ElementoDaMatriz.Dia:
                    return desativado ? Textos.DicaReativarDia : Textos.DicaDesativarDia;
                case ElementoDaMatriz.Manha:
                    return desativado ? Textos.DicaReativarManha : Textos.DicaDesativarManha;
                default:
                    return desativado ? Textos.DicaReativarTarde : Textos.DicaDesativarTarde;
            }
        }
    }
}
