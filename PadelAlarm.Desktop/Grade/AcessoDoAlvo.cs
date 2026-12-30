using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Checkbox, cadeado, 3 pontinhos, botao do cabecalho ou rotulo do horario. Acionar por aqui passa pela mesma
    /// trava do Modo Edicao que o clique.
    /// </summary>
    internal sealed class AcessoDoAlvo : AccessibleObject
    {
        private readonly MatrizDaGrade _matriz;
        private readonly AcessoDaMatriz _pai;
        private readonly AlvoDaMatriz _alvo;

        public AcessoDoAlvo(MatrizDaGrade matriz, AcessoDaMatriz pai, AlvoDaMatriz alvo)
        {
            _matriz = matriz;
            _pai = pai;
            _alvo = alvo;
        }

        public override AccessibleObject Parent
        {
            get { return _pai; }
        }

        public override string Name
        {
            get { return Existe ? NomesDaMatriz.Obter(_alvo, _matriz) : string.Empty; }
        }

        /// <summary>AutomationId, sem acento e sem depender do periodo do horario.</summary>
        public string Identificador
        {
            get { return Existe ? NomesDaMatriz.ObterIdentificador(_alvo, _matriz) : string.Empty; }
        }

        public override string Description
        {
            get
            {
                if (Existe && _alvo.Elemento == ElementoDaMatriz.Horario)
                {
                    return _matriz.EstaEmAndamento(_alvo.Linha) ? Textos.LeitorAcontecendoAgora : null;
                }

                return !Existe || _alvo.Dia == null || _alvo.EhDoCabecalho
                    ? null
                    : TextoDaCelula.Descrever(_matriz.ObterLinha(_alvo).Estados[_alvo.Dia.Value]);
            }
        }

        public override AccessibleRole Role
        {
            get
            {
                switch (_alvo.Elemento)
                {
                    case ElementoDaMatriz.Horario:
                        return AccessibleRole.StaticText;
                    case ElementoDaMatriz.Menu:
                        return AccessibleRole.PushButton;
                    default:
                        return AccessibleRole.CheckButton;
                }
            }
        }

        public override AccessibleStates State
        {
            get
            {
                if (!Existe)
                {
                    return AccessibleStates.Unavailable;
                }

                AccessibleStates estado = _matriz.EstaVisivel(_alvo) ? AccessibleStates.None : AccessibleStates.Offscreen;
                if (Role != AccessibleRole.CheckButton)
                {
                    return estado;
                }

                switch (_matriz.ObterMarcacao(_alvo))
                {
                    case CheckState.Checked:
                        return estado | AccessibleStates.Checked;
                    case CheckState.Indeterminate:
                        return estado | AccessibleStates.Mixed;
                    default:
                        return estado;
                }
            }
        }

        public override Rectangle Bounds
        {
            get
            {
                return Existe && _matriz.IsHandleCreated
                    ? _matriz.RectangleToScreen(_matriz.Geometria.Obter(_alvo))
                    : Rectangle.Empty;
            }
        }

        public override string DefaultAction
        {
            get
            {
                switch (Role)
                {
                    case AccessibleRole.StaticText:
                        return null;
                    case AccessibleRole.PushButton:
                        return Textos.Abrir;
                    default:
                        return Textos.LeitorAcaoAlternar;
                }
            }
        }

        /// <summary>Falso para quem ainda segura um elemento de uma grade que ja mudou de tamanho.</summary>
        private bool Existe
        {
            get { return _matriz.Alvos.Contains(_alvo); }
        }

        public override void DoDefaultAction()
        {
            if (Existe)
            {
                _matriz.Acionar(_alvo);
            }
        }

        internal bool EhDo(AlvoDaMatriz alvo)
        {
            return ReferenceEquals(_alvo, alvo);
        }
    }
}
