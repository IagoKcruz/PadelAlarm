using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Acessibilidade;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Horarios x dias, desenhada em um controle so: com um controle por checkbox seriam centenas de janelas do
    /// Windows, lentas no PC do clube. Nao decide nada, apenas avisa onde clicaram. Como o Windows so enxerga um
    /// controle, cada parte aparece para o leitor de tela e o UI Automation por AcessoDaMatriz.
    /// </summary>
    internal sealed class MatrizDaGrade : Control
    {
        /// <summary>Pixels em volta do que mudou, para nenhuma borda ficar pela metade.</summary>
        private const int FolgaDaRepintura = 2;

        internal static readonly IReadOnlyList<ElementoDaMatriz> BotoesDoCabecalho = new[]
        {
            ElementoDaMatriz.Dia,
            ElementoDaMatriz.Manha,
            ElementoDaMatriz.Tarde
        };

        private static readonly ElementoDaMatriz[] CheckBoxes =
        {
            ElementoDaMatriz.TodosOsBips,
            ElementoDaMatriz.BipFinal,
            ElementoDaMatriz.BipPreFinal
        };

        // Guardados aqui para a pintura nao ler recurso.
        private static readonly string TextoSemHorarios = Textos.GradeSemHorarios;
        private static readonly string TituloDosHorarios = Textos.GradeColunaHorario;
        private static readonly string ModeloDoDiaDeHoje = Textos.GradeDiaDeHoje;
        private static readonly string TextoNaoReplicado = Textos.GradeHorarioNaoReplicado;
        private static readonly string TextoNaoToca = Textos.GradeDiaNaoToca;
        private static readonly string TextoEmAndamento = Textos.GradeHorarioEmAndamento;
        private static readonly string LegendaFechado = Textos.GradeCadeadoFechado;
        private static readonly string LegendaTemporario = Textos.GradeAlteracaoTemporaria;

        private readonly BarraDeRolagem _rolagem = new BarraDeRolagem { Dock = DockStyle.Right };
        private readonly ToolTip _dica = new ToolTip { InitialDelay = 400, AutoPopDelay = 15000 };
        private readonly PinceisECanetas _tintas = new PinceisECanetas();
        private Font _fonteForte;
        private Font _fontePequena;
        private Font _fonteDoHorario;
        private int _alturaDaFonte;
        private int _larguraDoRotulo;
        private GeometriaDaMatriz _geometria;

        private IReadOnlyList<LinhaDaMatriz> _linhas = Array.Empty<LinhaDaMatriz>();
        private EstadosDoCabecalho _cabecalho = new EstadosDoCabecalho(Array.Empty<LinhaDaMatriz>());
        private DiaDaSemana _hoje;
        private HorarioNaData _atual;
        private AlvoDaMatriz _alvoSobMouse;
        private bool _editavel;
        private ProvedorDaMatriz _provedor;

        public MatrizDaGrade()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                    | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
                true);
            BackColor = Color.White;
            Name = "Matriz";
            AccessibleName = Textos.LeitorGrade;
            _rolagem.AccessibleName = Textos.LeitorRolagemDaGrade;
            CriarFontes();
            _rolagem.ValorAlterado += (remetente, argumentos) => Invalidate();
            Controls.Add(_rolagem);
        }

        public event EventHandler<AlvoAcionadoEventArgs> AlvoAcionado;

        /// <summary>So muda a aparencia: quem recusa a acao com o Modo Edicao desligado e a TelaDeGrade.</summary>
        public bool Editavel
        {
            get
            {
                return _editavel;
            }

            set
            {
                _editavel = value;
                Invalidate();
            }
        }

        /// <summary>Tudo o que existe na matriz, na ordem de leitura.</summary>
        internal IReadOnlyList<AlvoDaMatriz> Alvos { get; private set; } = Array.Empty<AlvoDaMatriz>();

        /// <summary>
        /// A mesma enquanto nada mudar. Largura e rolagem sao conferidas aqui porque mudam por fora: a barra tambem muda
        /// de largura com o DPI. As linhas e a fonte descartam a guardada.
        /// </summary>
        internal GeometriaDaMatriz Geometria
        {
            get
            {
                int largura = ClientSize.Width - _rolagem.Width;
                if (_geometria == null || _geometria.LarguraUtil != largura || _geometria.Deslocamento != _rolagem.Valor)
                {
                    _geometria = new GeometriaDaMatriz(
                        _alturaDaFonte,
                        largura,
                        _rolagem.Valor,
                        _linhas.Select(linha => linha.PossuiHorarioProprio).ToList(),
                        _larguraDoRotulo);
                }

                return _geometria;
            }
        }

        /// <param name="atual">O horario em andamento, ou null no intervalo entre horarios.</param>
        public void Mostrar(
            IReadOnlyList<LinhaDaMatriz> linhas,
            DiaDaSemana hoje,
            HorarioNaData atual)
        {
            EstadosDoCabecalho cabecalho = new EstadosDoCabecalho(linhas);
            bool mudaTudo = hoje != _hoje
                || atual?.HorarioId != _atual?.HorarioId
                || atual?.Dia != _atual?.Dia
                || !AreaAlterada.TemAsMesmasLinhas(_linhas, linhas);
            Rectangle area = mudaTudo
                ? ClientRectangle
                : AreaAlterada.Juntar(
                    AreaAlterada.Juntar(
                        AreaAlterada.Obter(_linhas, linhas, Geometria, ClientSize.Height),
                        AreaAlterada.Obter(_cabecalho, cabecalho, Geometria)),
                    ObterAreaDoRealce(_alvoSobMouse));

            _linhas = linhas;
            _cabecalho = cabecalho;
            _hoje = hoje;
            _atual = atual;
            _alvoSobMouse = null;
            if (mudaTudo)
            {
                _geometria = null;
            }

            AtualizarAlvos();
            AjustarRolagem();
            Repintar(area);
        }

        /// <summary>Rola ate a linha ficar no meio da area visivel, ou o mais perto disso que a lista permitir.</summary>
        internal void Centralizar(int horarioId)
        {
            int linha = _linhas.ToList().FindIndex(candidata => candidata.Horario.Id == horarioId);
            if (linha < 0)
            {
                return;
            }

            GeometriaDaMatriz geometria = Geometria;
            Rectangle area = geometria.ObterHorario(linha);
            int visivel = ClientSize.Height - geometria.AlturaDoCabecalho;
            _rolagem.Valor += area.Y - geometria.AlturaDoCabecalho - ((visivel - area.Height) / 2);
        }

        internal bool EstaEmAndamento(int linha)
        {
            return _atual != null && _linhas[linha].Horario.Id == _atual.HorarioId;
        }

        internal AlvoDaMatriz LocalizarAlvo(Point ponto)
        {
            GeometriaDaMatriz geometria = Geometria;
            bool noCabecalho = ponto.Y < geometria.AlturaDoCabecalho;
            return Alvos.FirstOrDefault(alvo => alvo.Elemento != ElementoDaMatriz.Horario
                && alvo.EhDoCabecalho == noCabecalho
                && geometria.Obter(alvo).Contains(ponto));
        }

        internal LinhaDaMatriz ObterLinha(AlvoDaMatriz alvo)
        {
            return _linhas[alvo.Linha];
        }

        internal CheckState ObterMarcacao(AlvoDaMatriz alvo)
        {
            if (alvo.EhDoCabecalho)
            {
                return _cabecalho.EstaDesativado(alvo.Dia.Value, alvo.Elemento) ? CheckState.Checked : CheckState.Unchecked;
            }

            EstadoDaCelula estado = ObterLinha(alvo).Estados[alvo.Dia.Value];
            if (alvo.Elemento == ElementoDaMatriz.Cadeado)
            {
                return estado.CadeadoFechado ? CheckState.Checked : CheckState.Unchecked;
            }

            return MarcacaoDaCelula.Obter(alvo.Elemento, estado.Configuracao);
        }

        internal bool EstaVisivel(AlvoDaMatriz alvo)
        {
            GeometriaDaMatriz geometria = Geometria;
            Rectangle area = geometria.Obter(alvo);
            return Visible && (alvo.EhDoCabecalho
                || (area.Y >= geometria.AlturaDoCabecalho && area.Bottom <= ClientSize.Height));
        }

        /// <summary>Mesmo caminho do clique, para quem nao usa o mouse.</summary>
        internal void Acionar(AlvoDaMatriz alvo)
        {
            if (!EstaVisivel(alvo))
            {
                GeometriaDaMatriz geometria = Geometria;
                _rolagem.Valor += geometria.ObterHorario(alvo.Linha).Y - geometria.AlturaDoCabecalho;
            }

            Rectangle area = Geometria.Obter(alvo);
            Acionar(alvo, new Point(area.X, area.Bottom));
        }

        internal void Rolar(int delta)
        {
            _rolagem.Valor -= Math.Sign(delta) * Geometria.AlturaDaLinha;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new AcessoDaMatriz(this);
        }

        protected override void WndProc(ref Message m)
        {
            if (!RespostaDeAutomacao.Responder(this, ref m, () => _provedor = _provedor ?? new ProvedorDaMatriz(this)))
            {
                base.WndProc(ref m);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            GeometriaDaMatriz geometria = Geometria;
            Rectangle recorte = e.ClipRectangle;
            for (int linha = 0; linha < _linhas.Count; linha++)
            {
                Rectangle horario = geometria.ObterHorario(linha);
                if (horario.Bottom > Math.Max(geometria.AlturaDoCabecalho, recorte.Y)
                    && horario.Y < Math.Min(ClientSize.Height, recorte.Bottom))
                {
                    DesenharLinha(e.Graphics, geometria, linha, recorte);
                }
            }

            if (_linhas.Count == 0)
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    TextoSemHorarios,
                    Font,
                    ClientRectangle,
                    Aparencia.TextoSecundario,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            }

            // Por ultimo, para cobrir a linha que estiver passando por baixo na rolagem.
            if (recorte.Y < geometria.AlturaDoCabecalho)
            {
                DesenharCabecalho(e.Graphics, geometria, recorte);
            }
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
            Cursor = alvo != null && _editavel ? Cursors.Hand : Cursors.Default;
            if (alvo == null ? _alvoSobMouse == null : alvo.EhIgual(_alvoSobMouse))
            {
                return;
            }

            Rectangle area = AreaAlterada.Juntar(ObterAreaDoRealce(_alvoSobMouse), ObterAreaDoRealce(alvo));
            _alvoSobMouse = alvo;
            _dica.SetToolTip(this, ObterDica(alvo));
            Repintar(area);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Rectangle area = ObterAreaDoRealce(_alvoSobMouse);
            _alvoSobMouse = null;
            Repintar(area);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Rolar(e.Delta);

            // Sem isto o Windows repassa a roda para a janela, que rolaria de novo.
            HandledMouseEventArgs tratavel = e as HandledMouseEventArgs;
            if (tratavel != null)
            {
                tratavel.Handled = true;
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

            // A espessura das canetas acompanha a fonte: as do tamanho antigo nao servem mais.
            _tintas.Limpar();
            AjustarRolagem();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dica.Dispose();
                _tintas.Dispose();
                DescartarFontes();
            }

            base.Dispose(disposing);
        }

        private void AtualizarAlvos()
        {
            List<AlvoDaMatriz> alvos = Calendario.DiasDaSemana
                .SelectMany(dia => BotoesDoCabecalho.Select(elemento => new AlvoDaMatriz(elemento, -1, dia)))
                .ToList();
            for (int linha = 0; linha < _linhas.Count; linha++)
            {
                alvos.Add(new AlvoDaMatriz(ElementoDaMatriz.Horario, linha, null));
                foreach (DiaDaSemana dia in Calendario.DiasDaSemana.Where(dia => _linhas[linha].Estados[dia] != null))
                {
                    alvos.AddRange(CheckBoxes.Select(elemento => new AlvoDaMatriz(elemento, linha, dia)));
                    alvos.Add(new AlvoDaMatriz(ElementoDaMatriz.Cadeado, linha, dia));
                    alvos.Add(new AlvoDaMatriz(ElementoDaMatriz.Menu, linha, dia));
                }
            }

            // Trocar a lista a cada gravacao faria o leitor de tela perder o elemento em que ele esta.
            if (alvos.Count != Alvos.Count || !alvos.Zip(Alvos, (novo, atual) => novo.EhIgual(atual)).All(igual => igual))
            {
                Alvos = alvos;
            }
        }

        private bool EstaSobMouse(ElementoDaMatriz elemento, int linha, DiaDaSemana dia)
        {
            return _editavel && _alvoSobMouse != null
                && _alvoSobMouse.EhIgual(new AlvoDaMatriz(elemento, linha, dia));
        }

        /// <summary>So o menu e os botoes do cabecalho mudam de cor com o mouse em cima, e so com a edicao ligada.</summary>
        private Rectangle ObterAreaDoRealce(AlvoDaMatriz alvo)
        {
            bool possuiRealce = _editavel
                && alvo != null
                && (alvo.EhDoCabecalho || alvo.Elemento == ElementoDaMatriz.Menu);
            return possuiRealce ? Geometria.Obter(alvo) : Rectangle.Empty;
        }

        /// <summary>Uma chamada por mudanca, com tudo junto: varias pequenas custam mais ao Windows.</summary>
        private void Repintar(Rectangle area)
        {
            if (!area.IsEmpty)
            {
                Invalidate(Rectangle.Inflate(area, FolgaDaRepintura, FolgaDaRepintura));
            }
        }

        private void CriarFontes()
        {
            _fonteForte = Aparencia.CriarFonteForte(Font.SizeInPoints);
            _fontePequena = new Font(Font.FontFamily, Font.SizeInPoints * 0.85F);
            _fonteDoHorario = Aparencia.CriarFonteForte(Font.SizeInPoints * 1.15F);
            _larguraDoRotulo = CheckBoxes.Max(elemento => TextRenderer.MeasureText(
                MarcacaoDaCelula.ObterRotulo(elemento), Font, Size.Empty, TextFormatFlags.NoPadding).Width);
            _alturaDaFonte = Font.Height;
            _geometria = null;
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
                Acionar(alvo, e.Location);
            }
        }

        private void Acionar(AlvoDaMatriz alvo, Point posicao)
        {
            if (alvo.Elemento != ElementoDaMatriz.Horario)
            {
                AlvoAcionado?.Invoke(this, new AlvoAcionadoEventArgs(alvo, posicao));
            }
        }

        private string ObterDica(AlvoDaMatriz alvo)
        {
            if (alvo == null)
            {
                return null;
            }

            string situacao = alvo.EhDoCabecalho
                ? string.Empty
                : TextoDaCelula.Descrever(ObterLinha(alvo).Estados[alvo.Dia.Value]) + "\n";
            return situacao + (_editavel ? ObterDicaDaAcao(alvo) : Textos.DicaLigarModoEdicao);
        }

        private string ObterDicaDaAcao(AlvoDaMatriz alvo)
        {
            switch (alvo.Elemento)
            {
                case ElementoDaMatriz.Dia:
                case ElementoDaMatriz.Manha:
                case ElementoDaMatriz.Tarde:
                    return ObterDicaDoCabecalho(alvo);
                case ElementoDaMatriz.Menu:
                    return Textos.DicaMenuDaCelula;
                case ElementoDaMatriz.Cadeado:
                    return ObterMarcacao(alvo) == CheckState.Checked
                        ? Textos.DicaCadeadoFechado
                        : Textos.DicaCadeadoAberto;
                default:
                    return Textos.DicaCheckBox;
            }
        }

        private string ObterDicaDoCabecalho(AlvoDaMatriz alvo)
        {
            bool desativado = ObterMarcacao(alvo) == CheckState.Checked;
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

        private void AjustarRolagem()
        {
            GeometriaDaMatriz geometria = Geometria;
            _rolagem.Ajustar(
                geometria.ObterAlturaTotal(_linhas.Count), ClientSize.Height - geometria.AlturaDoCabecalho);
        }

        private void DesenharCabecalho(Graphics graphics, GeometriaDaMatriz geometria, Rectangle recorte)
        {
            Rectangle faixa = new Rectangle(0, 0, ClientSize.Width, geometria.AlturaDoCabecalho);
            Preencher(graphics, Color.White, faixa);
            Rectangle canto = new Rectangle(
                geometria.Escalar(6), 0, geometria.LarguraDosHorarios, geometria.AlturaDoCabecalho);
            TextRenderer.DrawText(
                graphics,
                TituloDosHorarios,
                _fonteForte,
                canto,
                Aparencia.TextoSecundario,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana
                .Where(dia => geometria.ObterCabecalho(dia).IntersectsWith(recorte)))
            {
                DesenharCabecalhoDoDia(graphics, geometria, dia);
            }

            DesenharDivisoria(graphics, faixa);
        }

        private void DesenharCabecalhoDoDia(Graphics graphics, GeometriaDaMatriz geometria, DiaDaSemana dia)
        {
            bool diaDesativado = _cabecalho.EstaDesativado(dia, ElementoDaMatriz.Dia);
            bool hoje = dia == _hoje;
            if (diaDesativado || hoje)
            {
                Rectangle area = geometria.ObterCabecalho(dia);
                Rectangle fundo = Rectangle.FromLTRB(
                    area.X + geometria.Escalar(1), 0, area.Right - geometria.Escalar(1), area.Bottom - geometria.Escalar(2));
                Color cor = diaDesativado ? Aparencia.Linha : Aparencia.FundoLigado;
                Desenhar(graphics, fundo, geometria.Escalar(7), cor, cor);
            }

            Color corAtiva = hoje ? Aparencia.LigadoSobMouse : Aparencia.Texto;
            DesenharCentralizado(
                graphics,
                hoje ? Modelo.Preencher(ModeloDoDiaDeHoje, NomesDeDias.Obter(dia)) : NomesDeDias.Obter(dia),
                _fonteForte,
                diaDesativado ? Aparencia.TextoSecundario : corAtiva,
                geometria.ObterNomeDoDia(dia));

            foreach (ElementoDaMatriz elemento in BotoesDoCabecalho)
            {
                DesenharBotaoDoCabecalho(graphics, geometria, dia, elemento);
            }
        }

        private void DesenharBotaoDoCabecalho(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            DiaDaSemana dia,
            ElementoDaMatriz elemento)
        {
            Rectangle area = geometria.ObterBotaoDoCabecalho(dia, elemento);
            bool desativado = _cabecalho.EstaDesativado(dia, elemento);
            if (_editavel || desativado)
            {
                Color fundoAtivo = EstaSobMouse(elemento, -1, dia) ? Aparencia.FundoSuave : Color.White;
                Desenhar(
                    graphics,
                    area,
                    geometria.Escalar(5),
                    desativado ? Aparencia.FundoTravado : fundoAtivo,
                    desativado ? Aparencia.BordaTravada : Aparencia.Contorno);
            }

            Color textoAtivo = _editavel ? Aparencia.Texto : Aparencia.TextoSecundario;
            DesenharCentralizado(
                graphics,
                BotaoDoCabecalho.ObterTexto(elemento, desativado, _editavel),
                _fontePequena,
                desativado ? Aparencia.Travado : textoAtivo,
                area);
        }

        private void DesenharLinha(Graphics graphics, GeometriaDaMatriz geometria, int linha, Rectangle recorte)
        {
            LinhaDaMatriz dados = _linhas[linha];
            Rectangle faixa = new Rectangle(
                0, geometria.ObterHorario(linha).Y, geometria.ObterSemana(linha).Right, geometria.ObterHorario(linha).Height);
            bool emAndamento = EstaEmAndamento(linha);
            Preencher(
                graphics,
                emAndamento ? Aparencia.FundoLigado : Aparencia.FundoDeHoje,
                emAndamento ? faixa : geometria.ObterCelula(linha, _hoje));
            DesenharDivisoria(graphics, faixa);
            if (geometria.ObterHorario(linha).IntersectsWith(recorte))
            {
                DesenharHorario(graphics, geometria, linha, dados);
            }

            if (dados.NaoToca)
            {
                Rectangle semana = Rectangle.Inflate(
                    geometria.ObterSemana(linha), -geometria.Escalar(3), -geometria.Escalar(6));
                DesenharAviso(
                    graphics,
                    geometria,
                    semana,
                    TextoNaoReplicado);
                return;
            }

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana
                .Where(dia => geometria.ObterCelula(linha, dia).IntersectsWith(recorte)))
            {
                EstadoDaCelula estado = dados.Estados[dia];
                if (estado == null)
                {
                    DesenharAviso(graphics, geometria, geometria.ObterFundoDaCelula(linha, dia), TextoNaoToca);
                }
                else
                {
                    DesenharCelula(graphics, geometria, linha, dia, estado);
                }
            }

            if (emAndamento)
            {
                // Por cima: o cadeado e a alteracao temporaria continuam com as cores deles por baixo.
                Formas.Contornar(
                    graphics,
                    geometria.ObterCelula(linha, _atual.Dia),
                    geometria.Escalar(8),
                    _tintas.ObterCaneta(Aparencia.Ligado, geometria.Escalar(3)));
            }
        }

        private void DesenharAviso(Graphics graphics, GeometriaDaMatriz geometria, Rectangle area, string texto)
        {
            Desenhar(graphics, area, geometria.Escalar(7), Aparencia.FundoDeAviso, Aparencia.BordaDeAviso);
            DesenharCentralizado(graphics, texto, _fonteForte, Aparencia.TextoDeAviso, area);
        }

        /// <summary>So identifica a linha; o cadastro fica na aba propria.</summary>
        private void DesenharHorario(Graphics graphics, GeometriaDaMatriz geometria, int linha, LinhaDaMatriz dados)
        {
            Rectangle area = geometria.ObterHorario(linha);
            if (EstaEmAndamento(linha))
            {
                DesenharHorarioEmAndamento(graphics, geometria, area, dados);
                return;
            }

            TextRenderer.DrawText(
                graphics,
                dados.Horario.ToString(),
                _fonteDoHorario,
                Rectangle.FromLTRB(area.X + geometria.Escalar(6), area.Y, area.Right, area.Bottom),
                Aparencia.Texto,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
        }

        private void DesenharHorarioEmAndamento(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            LinhaDaMatriz dados)
        {
            Rectangle fundo = Rectangle.Inflate(area, -geometria.Escalar(2), -geometria.Escalar(4));
            Desenhar(graphics, fundo, geometria.Escalar(7), Aparencia.Ligado, Aparencia.Ligado);
            int meio = fundo.Y + (fundo.Height / 2);
            int altura = geometria.Escalar(21);
            DesenharCentralizado(
                graphics,
                dados.Horario.ToString(),
                _fonteDoHorario,
                Color.White,
                new Rectangle(fundo.X, meio - altura, fundo.Width, altura));
            DesenharCentralizado(
                graphics, TextoEmAndamento, _fonteForte, Color.White, new Rectangle(fundo.X, meio, fundo.Width, altura));
        }

        private void DesenharMenu(Graphics graphics, GeometriaDaMatriz geometria, int linha, DiaDaSemana dia)
        {
            Rectangle area = geometria.ObterMenu(linha, dia);
            if (EstaSobMouse(ElementoDaMatriz.Menu, linha, dia))
            {
                Desenhar(graphics, area, geometria.Escalar(6), Aparencia.Linha, Aparencia.Contorno);
            }

            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float ponto = geometria.Escalar(4);
            SolidBrush pincel = _tintas.ObterPincel(_editavel ? Aparencia.Texto : Aparencia.Destravado);
            for (int indice = -1; indice <= 1; indice++)
            {
                graphics.FillEllipse(
                    pincel,
                    area.X + ((area.Width - ponto) / 2),
                    area.Y + ((area.Height - ponto) / 2) + (indice * ponto * 1.6F),
                    ponto,
                    ponto);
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
            if (estado.CadeadoFechado || estado.PossuiAlteracao || estado.DifereDoMolde)
            {
                Color fundoAberto = estado.PossuiAlteracao ? Aparencia.FundoTemporario : Color.White;
                Color bordaDoCadeado = estado.CadeadoFechado ? Aparencia.BordaTravada : Aparencia.BordaTemporaria;
                Desenhar(
                    graphics,
                    geometria.ObterFundoDaCelula(linha, dia),
                    geometria.Escalar(7),
                    estado.CadeadoFechado ? Aparencia.FundoTravado : fundoAberto,
                    estado.DifereDoMolde ? Aparencia.Proprio : bordaDoCadeado);
            }

            if (estado.DifereDoMolde)
            {
                DesenharFaixa(graphics, geometria, geometria.ObterFaixa(linha, dia), estado);
            }

            foreach (ElementoDaMatriz elemento in CheckBoxes)
            {
                DesenharCheckBox(graphics, geometria, geometria.ObterCheckBox(linha, dia, elemento), elemento, estado);
            }

            DesenharCadeado(graphics, geometria, geometria.ObterCadeado(linha, dia), estado);
            DesenharMenu(graphics, geometria, linha, dia);
        }

        private void DesenharFaixa(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            EstadoDaCelula estado)
        {
            Desenhar(graphics, area, geometria.Escalar(7), Aparencia.Proprio, Aparencia.Proprio);
            IReadOnlyList<string> textos = TextoDaCelula.ObterFaixa(estado);
            string texto = textos.FirstOrDefault(candidato =>
                    TextRenderer.MeasureText(candidato, _fonteForte, Size.Empty, TextFormatFlags.NoPadding).Width
                        <= area.Width - geometria.Escalar(8))
                ?? textos.Last();
            DesenharCentralizado(graphics, texto, _fonteForte, Color.White, area);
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
            DesenhoDeCheckBox.Desenhar(graphics, caixa, marcacao, _tintas);

            bool naoToca = elemento == ElementoDaMatriz.BipPreFinal
                && AvisosDaConfiguracao.PreFinalNaoCabe(estado.Horario, estado.Configuracao);
            Color corNormal = marcacao == CheckState.Unchecked ? Aparencia.TextoSecundario : Aparencia.Texto;
            int margem = geometria.Escalar(4);
            Rectangle texto = Rectangle.FromLTRB(caixa.Right + margem, area.Y, area.Right, area.Bottom);
            TextRenderer.DrawText(
                graphics,
                MarcacaoDaCelula.ObterRotulo(elemento),
                Font,
                texto,
                naoToca ? Aparencia.Perigo : corNormal,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void DesenharCadeado(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            EstadoDaCelula estado)
        {
            bool comLegenda = !geometria.Estreita && (estado.CadeadoFechado || estado.PossuiAlteracao);
            int altura = geometria.Escalar(estado.CadeadoFechado ? 28 : 24);

            // Aberto ele e mais largo, por causa da haste que sai para o lado.
            altura = Math.Min(altura, area.Width * 20 / (estado.CadeadoFechado ? 15 : 23));
            int topo = comLegenda ? geometria.Escalar(10) : (area.Height - altura) / 2;
            Rectangle simbolo = new Rectangle(area.X, area.Y + topo, area.Width, altura);
            DesenhoDeCadeado.Desenhar(graphics, simbolo, estado.CadeadoFechado, _tintas);

            if (!comLegenda)
            {
                return;
            }

            // A legenda e um pouco mais larga que o cadeado; ha folga dos dois lados.
            int folga = geometria.Escalar(6);
            Rectangle texto = Rectangle.FromLTRB(
                area.X - folga, simbolo.Bottom, area.Right + geometria.Escalar(3), area.Bottom - geometria.Escalar(5));
            DesenharCentralizado(
                graphics,
                estado.CadeadoFechado ? LegendaFechado : LegendaTemporario,
                _fontePequena,
                estado.CadeadoFechado ? Aparencia.Travado : Aparencia.TextoTemporario,
                texto);
        }

        private void Desenhar(Graphics graphics, Rectangle area, float raio, Color fundo, Color borda)
        {
            Formas.Desenhar(graphics, area, raio, _tintas.ObterPincel(fundo), _tintas.ObterCaneta(borda));
        }

        private void Preencher(Graphics graphics, Color cor, Rectangle area)
        {
            graphics.FillRectangle(_tintas.ObterPincel(cor), area);
        }

        private void DesenharDivisoria(Graphics graphics, Rectangle area)
        {
            graphics.DrawLine(
                _tintas.ObterCaneta(Aparencia.Linha), area.X, area.Bottom - 1, area.Right - 1, area.Bottom - 1);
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
