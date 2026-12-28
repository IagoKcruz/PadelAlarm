using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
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

        private readonly BarraDeRolagem _rolagem = new BarraDeRolagem { Dock = DockStyle.Right };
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
            _rolagem.ValorAlterado += (remetente, argumentos) => Invalidate();
            Controls.Add(_rolagem);
        }

        public event EventHandler<AlvoAcionadoEventArgs> AlvoAcionado;

        private GeometriaDaMatriz Geometria
        {
            get
            {
                return new GeometriaDaMatriz(
                    Font.Height, ClientSize.Width - _rolagem.Width, _rolagem.Valor);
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
            _rolagem.Valor -= Math.Sign(e.Delta) * Geometria.AlturaDaLinha;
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
            _fonteForte = Aparencia.CriarFonteForte(Font.SizeInPoints);
            _fontePequena = new Font(Font.FontFamily, Font.SizeInPoints * 0.85F);
            _fonteDoHorario = Aparencia.CriarFonteForte(Font.SizeInPoints * 1.15F);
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
            _rolagem.Ajustar(
                _linhas.Count * geometria.AlturaDaLinha, ClientSize.Height - geometria.AlturaDoCabecalho);
        }

        private void DesenharCabecalho(Graphics graphics, GeometriaDaMatriz geometria)
        {
            Rectangle faixa = new Rectangle(0, 0, ClientSize.Width, geometria.AlturaDoCabecalho);
            Preencher(graphics, Color.White, faixa);
            Rectangle canto = new Rectangle(
                geometria.Escalar(10), 0, geometria.LarguraDosHorarios, geometria.AlturaDoCabecalho);
            TextRenderer.DrawText(
                graphics,
                "Horário",
                _fonteForte,
                canto,
                Aparencia.TextoSecundario,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                DesenharCabecalhoDoDia(graphics, geometria, dia);
            }

            DesenharDivisoria(graphics, faixa);
        }

        private void DesenharCabecalhoDoDia(Graphics graphics, GeometriaDaMatriz geometria, DiaDaSemana dia)
        {
            bool desativado = _diasDesativados.Contains(dia);
            bool hoje = dia == _hoje;
            bool sobMouse = _alvoSobMouse != null
                && _alvoSobMouse.Elemento == ElementoDaMatriz.CabecalhoDoDia
                && _alvoSobMouse.Dia == dia;

            Rectangle area = geometria.ObterCabecalho(dia);
            Rectangle fundo = Rectangle.Inflate(area, -geometria.Escalar(3), -geometria.Escalar(3));
            Color cor = desativado
                ? Aparencia.Linha
                : hoje ? Aparencia.FundoLigado : sobMouse ? Aparencia.FundoSuave : Color.White;
            Formas.Desenhar(graphics, fundo, geometria.Escalar(7), cor, sobMouse ? Aparencia.Contorno : cor);

            int metade = area.Height / 2;
            DesenharCentralizado(
                graphics,
                NomesDeDias.Obter(dia) + (hoje ? " · hoje" : string.Empty),
                _fonteForte,
                desativado ? Aparencia.TextoSecundario : hoje ? Aparencia.LigadoSobMouse : Aparencia.Texto,
                Rectangle.FromLTRB(fundo.X, fundo.Y + geometria.Escalar(2), fundo.Right, metade + 1));
            DesenharCentralizado(
                graphics,
                desativado ? "Desativado · reativar" : "Desativar dia",
                _fontePequena,
                desativado ? Aparencia.Travado : Aparencia.TextoSecundario,
                Rectangle.FromLTRB(fundo.X, metade + 1, fundo.Right, fundo.Bottom - geometria.Escalar(2)));
        }

        private void DesenharLinha(Graphics graphics, GeometriaDaMatriz geometria, int linha)
        {
            LinhaDaMatriz dados = _linhas[linha];
            Rectangle faixa = new Rectangle(
                0, geometria.ObterHorario(linha).Y, geometria.ObterSemana(linha).Right, geometria.AlturaDaLinha);
            Preencher(graphics, Aparencia.FundoDeHoje, geometria.ObterCelula(linha, _hoje));
            DesenharDivisoria(graphics, faixa);
            DesenharHorario(graphics, geometria, linha, dados);

            if (dados.NaoToca)
            {
                Rectangle semana = Rectangle.Inflate(
                    geometria.ObterSemana(linha), -geometria.Escalar(3), -geometria.Escalar(6));
                DesenharAviso(
                    graphics,
                    geometria,
                    semana,
                    "Ainda não toca: clique em \"Configurar para os dias da semana\"");
                return;
            }

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                EstadoDaCelula estado = dados.Estados[dia];
                if (estado == null)
                {
                    DesenharAviso(graphics, geometria, geometria.ObterFundoDaCelula(linha, dia), "não toca");
                }
                else
                {
                    DesenharCelula(graphics, geometria, linha, dia, estado);
                }
            }
        }

        private void DesenharAviso(Graphics graphics, GeometriaDaMatriz geometria, Rectangle area, string texto)
        {
            Formas.Desenhar(
                graphics, area, geometria.Escalar(7), Aparencia.FundoDeAviso, Aparencia.BordaDeAviso);
            DesenharCentralizado(graphics, texto, _fonteForte, Aparencia.TextoDeAviso, area);
        }

        private void DesenharHorario(Graphics graphics, GeometriaDaMatriz geometria, int linha, LinhaDaMatriz dados)
        {
            Rectangle area = geometria.ObterHorario(linha);
            int margem = geometria.Escalar(10);
            Rectangle texto = new Rectangle(
                area.X + margem, area.Y + geometria.Escalar(13), area.Width - margem, geometria.Escalar(22));
            TextRenderer.DrawText(
                graphics, dados.Horario.ToString(), _fonteDoHorario, texto, Aparencia.Texto, TextFormatFlags.NoPadding);

            Rectangle resumo = new Rectangle(
                texto.X, texto.Bottom, geometria.ObterMenu(linha).X - texto.X, geometria.Escalar(18));
            TextRenderer.DrawText(
                graphics,
                dados.Resumo,
                _fontePequena,
                resumo,
                dados.PrecisaDeAtencao ? Aparencia.Perigo : Aparencia.TextoSecundario,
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
                Formas.Desenhar(graphics, area, geometria.Escalar(6), Aparencia.Linha, Aparencia.Linha);
            }

            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float ponto = geometria.Escalar(4);
            using (SolidBrush pincel = new SolidBrush(Aparencia.TextoSecundario))
            {
                for (int indice = -1; indice <= 1; indice++)
                {
                    graphics.FillEllipse(
                        pincel,
                        area.X + ((area.Width - ponto) / 2),
                        area.Y + ((area.Height - ponto) / 2) + (indice * ponto * 1.6F),
                        ponto,
                        ponto);
                }
            }

            graphics.SmoothingMode = anterior;
        }

        private void DesenharCelula(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            int linha,
            DiaDaSemana dia,
            EstadoDaCelula estado)
        {
            if (estado.CadeadoFechado || estado.PossuiAlteracao)
            {
                Formas.Desenhar(
                    graphics,
                    geometria.ObterFundoDaCelula(linha, dia),
                    geometria.Escalar(7),
                    estado.CadeadoFechado ? Aparencia.FundoTravado : Aparencia.FundoTemporario,
                    estado.CadeadoFechado ? Aparencia.BordaTravada : Aparencia.BordaTemporaria);
            }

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
            int lado = geometria.Escalar(14);
            Rectangle caixa = new Rectangle(area.X + 2, area.Y + ((area.Height - lado) / 2), lado, lado);
            DesenhoDeCheckBox.Desenhar(graphics, caixa, marcacao);

            int margem = geometria.Escalar(4);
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
            bool comLegenda = estado.CadeadoFechado || estado.PossuiAlteracao;
            int altura = geometria.Escalar(estado.CadeadoFechado ? 28 : 24);
            int topo = geometria.Escalar(comLegenda ? 10 : 18);
            Rectangle simbolo = new Rectangle(area.X, area.Y + topo, area.Width - geometria.Escalar(4), altura);
            DesenhoDeCadeado.Desenhar(graphics, simbolo, estado.CadeadoFechado);

            if (!comLegenda)
            {
                return;
            }

            Rectangle texto = Rectangle.FromLTRB(
                area.X - geometria.Escalar(4), simbolo.Bottom, area.Right - geometria.Escalar(4), area.Bottom - geometria.Escalar(5));
            DesenharCentralizado(
                graphics,
                estado.CadeadoFechado ? "Fechado" : "só 1 dia",
                _fontePequena,
                estado.CadeadoFechado ? Aparencia.Travado : Aparencia.TextoTemporario,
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
