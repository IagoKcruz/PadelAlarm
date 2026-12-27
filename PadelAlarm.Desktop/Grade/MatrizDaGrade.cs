using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Horarios x dias, desenhada em um controle so: com um controle por checkbox seriam centenas de janelas do
    /// Windows, lentas no PC do clube. Nao decide nada, apenas avisa onde clicaram.
    /// </summary>
    internal sealed class MatrizDaGrade : Control
    {
        private static readonly ElementoDaMatriz[] CheckBoxes =
        {
            ElementoDaMatriz.TodosOsBips,
            ElementoDaMatriz.BipFinal,
            ElementoDaMatriz.BipPreFinal
        };

        private readonly VScrollBar _rolagem = new VScrollBar { Dock = DockStyle.Right };
        private readonly ToolTip _dica = new ToolTip { InitialDelay = 400, AutoPopDelay = 15000 };
        private Font _fonteForte;
        private Font _fontePequena;
        private Font _fonteDoHorario;

        private IReadOnlyList<LinhaDaMatriz> _linhas = new LinhaDaMatriz[0];
        private ISet<DiaDaSemana> _diasDesativados = new HashSet<DiaDaSemana>();
        private DiaDaSemana _hoje;
        private AlvoDaMatriz _alvoSobMouse;

        public MatrizDaGrade()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                    | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
                true);
            BackColor = Color.White;
            CriarFontes();
            _rolagem.ValueChanged += (remetente, argumentos) => Invalidate();
            Controls.Add(_rolagem);
        }

        public event EventHandler<AlvoAcionadoEventArgs> AlvoAcionado;

        private GeometriaDaMatriz Geometria
        {
            get
            {
                return new GeometriaDaMatriz(
                    Font.Height, ClientSize.Width - _rolagem.Width, _rolagem.Enabled ? _rolagem.Value : 0);
            }
        }

        public void Mostrar(
            IReadOnlyList<LinhaDaMatriz> linhas,
            ISet<DiaDaSemana> diasDesativados,
            DiaDaSemana hoje)
        {
            _linhas = linhas;
            _diasDesativados = diasDesativados;
            _hoje = hoje;
            _alvoSobMouse = null;
            AjustarRolagem();
            Invalidate();
        }

        internal AlvoDaMatriz LocalizarAlvo(Point ponto)
        {
            GeometriaDaMatriz geometria = Geometria;
            if (ponto.Y < geometria.AlturaDoCabecalho)
            {
                return Calendario.DiasDaSemana
                    .Where(dia => geometria.ObterCabecalho(dia).Contains(ponto))
                    .Select(dia => new AlvoDaMatriz(ElementoDaMatriz.CabecalhoDoDia, -1, dia))
                    .FirstOrDefault();
            }

            for (int linha = 0; linha < _linhas.Count; linha++)
            {
                if (geometria.ObterMenu(linha).Contains(ponto))
                {
                    return new AlvoDaMatriz(ElementoDaMatriz.MenuDoHorario, linha, null);
                }

                foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
                {
                    if (_linhas[linha].Estados[dia] != null && geometria.ObterCelula(linha, dia).Contains(ponto))
                    {
                        return LocalizarNaCelula(geometria, linha, dia, ponto);
                    }
                }
            }

            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            GeometriaDaMatriz geometria = Geometria;
            for (int linha = 0; linha < _linhas.Count; linha++)
            {
                Rectangle horario = geometria.ObterHorario(linha);
                if (horario.Bottom > geometria.AlturaDoCabecalho && horario.Y < ClientSize.Height)
                {
                    DesenharLinha(e.Graphics, geometria, linha);
                }
            }

            if (_linhas.Count == 0)
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    "Nenhum horário cadastrado. Clique em \"Adicionar horário\" para começar.",
                    Font,
                    ClientRectangle,
                    Aparencia.TextoSecundario,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            }

            // Por ultimo, para cobrir a linha que estiver passando por baixo na rolagem.
            DesenharCabecalho(e.Graphics, geometria);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Acionar(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            // Dois cliques rapidos em um checkbox sao duas alteracoes, e nao um duplo clique.
            base.OnMouseDoubleClick(e);
            Acionar(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            AlvoDaMatriz alvo = LocalizarAlvo(e.Location);
            if (alvo == null ? _alvoSobMouse == null : alvo.EhIgual(_alvoSobMouse))
            {
                return;
            }

            _alvoSobMouse = alvo;
            Cursor = alvo == null ? Cursors.Default : Cursors.Hand;
            _dica.SetToolTip(this, ObterDica(alvo));
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _alvoSobMouse = null;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_rolagem.Enabled)
            {
                Rolar(_rolagem.Value - (Math.Sign(e.Delta) * Geometria.AlturaDaLinha));
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            AjustarRolagem();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            DescartarFontes();
            CriarFontes();
            AjustarRolagem();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dica.Dispose();
                DescartarFontes();
            }

            base.Dispose(disposing);
        }

        private static AlvoDaMatriz LocalizarNaCelula(
            GeometriaDaMatriz geometria,
            int linha,
            DiaDaSemana dia,
            Point ponto)
        {
            if (geometria.ObterCadeado(linha, dia).Contains(ponto))
            {
                return new AlvoDaMatriz(ElementoDaMatriz.Cadeado, linha, dia);
            }

            return CheckBoxes
                .Where(elemento => geometria.ObterCheckBox(linha, dia, elemento).Contains(ponto))
                .Select(elemento => new AlvoDaMatriz(elemento, linha, dia))
                .FirstOrDefault();
        }

        private void CriarFontes()
        {
            _fonteForte = new Font(Font, FontStyle.Bold);
            _fontePequena = new Font(Font.FontFamily, Font.SizeInPoints * 0.8F);
            _fonteDoHorario = new Font(Font.FontFamily, Font.SizeInPoints * 1.2F, FontStyle.Bold);
        }

        private void DescartarFontes()
        {
            _fonteForte?.Dispose();
            _fontePequena?.Dispose();
            _fonteDoHorario?.Dispose();
        }

        private void Acionar(MouseEventArgs e)
        {
            AlvoDaMatriz alvo = e.Button == MouseButtons.Left ? LocalizarAlvo(e.Location) : null;
            if (alvo != null)
            {
                AlvoAcionado?.Invoke(this, new AlvoAcionadoEventArgs(alvo, e.Location));
            }
        }

        private string ObterDica(AlvoDaMatriz alvo)
        {
            if (alvo == null)
            {
                return null;
            }

            switch (alvo.Elemento)
            {
                case ElementoDaMatriz.CabecalhoDoDia:
                    return _diasDesativados.Contains(alvo.Dia.Value)
                        ? "Clique para reativar o dia inteiro."
                        : "Clique para desativar o dia inteiro. Horários com cadeado fechado não mudam.";
                case ElementoDaMatriz.MenuDoHorario:
                    return "Opções deste horário";
                case ElementoDaMatriz.Cadeado:
                    return _linhas[alvo.Linha].Estados[alvo.Dia.Value].CadeadoFechado
                        ? "FECHADO: fica assim toda semana.\nClique para abrir: a alteração é desfeita na hora."
                        : "ABERTO: o que você mudar volta ao normal quando o dia acabar.\nClique para fechar e manter.";
                default:
                    return "Marcado: o bip toca. Desmarcado: não toca.";
            }
        }

        private void AjustarRolagem()
        {
            GeometriaDaMatriz geometria = new GeometriaDaMatriz(Font.Height, ClientSize.Width, 0);
            int conteudo = _linhas.Count * geometria.AlturaDaLinha;
            int visivel = Math.Max(1, ClientSize.Height - geometria.AlturaDoCabecalho);
            _rolagem.Enabled = conteudo > visivel;
            _rolagem.Maximum = Math.Max(0, conteudo - 1);
            _rolagem.LargeChange = visivel;
            _rolagem.SmallChange = geometria.AlturaDaLinha;
            Rolar(_rolagem.Value);
        }

        private void Rolar(int valor)
        {
            int limite = Math.Max(0, _rolagem.Maximum - _rolagem.LargeChange + 1);
            _rolagem.Value = Math.Max(0, Math.Min(limite, valor));
        }

        private void DesenharCabecalho(Graphics graphics, GeometriaDaMatriz geometria)
        {
            Rectangle canto = new Rectangle(0, 0, geometria.LarguraDosHorarios, geometria.AlturaDoCabecalho);
            Preencher(graphics, Aparencia.FundoDoCabecalho, canto);
            DesenharCentralizado(graphics, "Horários", _fonteForte, Color.White, canto);

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                bool desativado = _diasDesativados.Contains(dia);
                bool sobMouse = _alvoSobMouse != null
                    && _alvoSobMouse.Elemento == ElementoDaMatriz.CabecalhoDoDia
                    && _alvoSobMouse.Dia == dia;
                Color fundo = desativado
                    ? Aparencia.FundoDesativado
                    : dia == _hoje ? Aparencia.FundoDeHoje : Aparencia.FundoDoCabecalho;

                Rectangle area = geometria.ObterCabecalho(dia);
                Preencher(graphics, sobMouse ? ControlPaint.Light(fundo, 0.2F) : fundo, area);
                DesenharDivisoria(graphics, area);

                int metade = area.Height / 2;
                string nome = NomesDeDias.Obter(dia) + (dia == _hoje ? " (hoje)" : string.Empty);
                DesenharCentralizado(
                    graphics, nome, _fonteForte, Color.White, new Rectangle(area.X, 3, area.Width, metade));
                DesenharCentralizado(
                    graphics,
                    desativado ? "DESATIVADO - reativar" : "desativar o dia",
                    _fontePequena,
                    Color.White,
                    new Rectangle(area.X, metade, area.Width, metade - 2));
            }
        }

        private void DesenharLinha(Graphics graphics, GeometriaDaMatriz geometria, int linha)
        {
            LinhaDaMatriz dados = _linhas[linha];
            DesenharHorario(graphics, geometria, linha, dados);

            if (dados.NaoToca)
            {
                Rectangle semana = geometria.ObterSemana(linha);
                Preencher(graphics, Aparencia.FundoDeAviso, semana);
                DesenharDivisoria(graphics, semana);
                DesenharCentralizado(
                    graphics,
                    "Ainda não toca: clique em \"Configurar para os dias da semana\"",
                    _fonteForte,
                    Aparencia.TextoDeAviso,
                    semana);
                return;
            }

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                EstadoDaCelula estado = dados.Estados[dia];
                Rectangle area = geometria.ObterCelula(linha, dia);
                if (estado == null)
                {
                    Preencher(graphics, Aparencia.FundoDeAviso, area);
                    DesenharCentralizado(graphics, "não toca", Font, Aparencia.TextoDeAviso, area);
                }
                else
                {
                    DesenharCelula(graphics, geometria, linha, dia, estado);
                }

                DesenharDivisoria(graphics, area);
            }
        }

        private void DesenharHorario(Graphics graphics, GeometriaDaMatriz geometria, int linha, LinhaDaMatriz dados)
        {
            Rectangle area = geometria.ObterHorario(linha);
            Preencher(graphics, Color.FromArgb(241, 243, 245), area);
            DesenharDivisoria(graphics, area);

            int margem = geometria.Escalar(8);
            Rectangle texto = new Rectangle(
                area.X + margem, area.Y + geometria.Escalar(6), area.Width - margem, geometria.Escalar(24));
            TextRenderer.DrawText(
                graphics, dados.Horario.ToString(), _fonteDoHorario, texto, Aparencia.Texto, TextFormatFlags.NoPadding);

            Rectangle resumo = new Rectangle(
                texto.X, texto.Bottom, geometria.ObterMenu(linha).X - texto.X, geometria.Escalar(18));
            TextRenderer.DrawText(
                graphics,
                dados.Resumo,
                _fontePequena,
                resumo,
                dados.PrecisaDeAtencao ? Aparencia.Travado : Aparencia.TextoSecundario,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            DesenharMenu(graphics, geometria, linha);
        }

        private void DesenharMenu(Graphics graphics, GeometriaDaMatriz geometria, int linha)
        {
            Rectangle area = geometria.ObterMenu(linha);
            if (_alvoSobMouse != null
                && _alvoSobMouse.Elemento == ElementoDaMatriz.MenuDoHorario
                && _alvoSobMouse.Linha == linha)
            {
                Preencher(graphics, Aparencia.Linha, area);
            }

            int ponto = geometria.Escalar(4);
            using (SolidBrush pincel = new SolidBrush(Aparencia.Texto))
            {
                for (int indice = -1; indice <= 1; indice++)
                {
                    graphics.FillRectangle(
                        pincel,
                        area.X + ((area.Width - ponto) / 2),
                        area.Y + ((area.Height - ponto) / 2) + (indice * ponto * 2),
                        ponto,
                        ponto);
                }
            }
        }

        private void DesenharCelula(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            int linha,
            DiaDaSemana dia,
            EstadoDaCelula estado)
        {
            Rectangle area = geometria.ObterCelula(linha, dia);
            Color fundo = estado.CadeadoFechado
                ? Aparencia.FundoTravado
                : estado.PossuiAlteracao ? Aparencia.FundoTemporario : Color.White;
            Preencher(graphics, fundo, area);

            foreach (ElementoDaMatriz elemento in CheckBoxes)
            {
                DesenharCheckBox(graphics, geometria, geometria.ObterCheckBox(linha, dia, elemento), elemento, estado);
            }

            DesenharCadeado(graphics, geometria, geometria.ObterCadeado(linha, dia), estado);
        }

        private void DesenharCheckBox(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            ElementoDaMatriz elemento,
            EstadoDaCelula estado)
        {
            CheckState marcacao = MarcacaoDaCelula.Obter(elemento, estado.Configuracao);
            int lado = geometria.Escalar(13);
            Rectangle caixa = new Rectangle(area.X + 2, area.Y + ((area.Height - lado) / 2), lado, lado);
            DesenhoDeCheckBox.Desenhar(graphics, caixa, marcacao);

            int margem = geometria.Escalar(5);
            Rectangle texto = Rectangle.FromLTRB(caixa.Right + margem, area.Y, area.Right, area.Bottom);
            TextRenderer.DrawText(
                graphics,
                MarcacaoDaCelula.ObterRotulo(elemento),
                Font,
                texto,
                marcacao == CheckState.Unchecked ? Aparencia.TextoSecundario : Aparencia.Texto,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void DesenharCadeado(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            EstadoDaCelula estado)
        {
            int altura = geometria.Escalar(31);
            Rectangle simbolo = new Rectangle(area.X, area.Y + geometria.Escalar(4), area.Width, altura);
            DesenhoDeCadeado.Desenhar(graphics, simbolo, estado.CadeadoFechado);

            string legenda = estado.CadeadoFechado
                ? "FECHADO"
                : estado.PossuiAlteracao ? "temporário" : "aberto";
            Rectangle texto = Rectangle.FromLTRB(area.X, simbolo.Bottom + 1, area.Right, area.Bottom - 1);
            DesenharCentralizado(
                graphics,
                legenda,
                _fontePequena,
                estado.CadeadoFechado ? Aparencia.Travado : Aparencia.TextoSecundario,
                texto);
        }

        private static void Preencher(Graphics graphics, Color cor, Rectangle area)
        {
            using (SolidBrush pincel = new SolidBrush(cor))
            {
                graphics.FillRectangle(pincel, area);
            }
        }

        private static void DesenharDivisoria(Graphics graphics, Rectangle area)
        {
            using (Pen caneta = new Pen(Aparencia.Linha))
            {
                graphics.DrawLine(caneta, area.Right - 1, area.Y, area.Right - 1, area.Bottom - 1);
                graphics.DrawLine(caneta, area.X, area.Bottom - 1, area.Right - 1, area.Bottom - 1);
            }
        }

        private static void DesenharCentralizado(Graphics graphics, string texto, Font fonte, Color cor, Rectangle area)
        {
            TextRenderer.DrawText(
                graphics,
                texto,
                fonte,
                area,
                cor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
                    | TextFormatFlags.EndEllipsis);
        }
    }
}
