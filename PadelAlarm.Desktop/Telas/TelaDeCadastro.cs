using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O molde da semana: a lista de horarios e o botao que os leva para os dias.</summary>
    internal sealed class TelaDeCadastro : TelaBase
    {
        private const int MargemDasLinhas = 12;
        private const int MargemDasCaixas = 3;

        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IRelogio _relogio;
        private readonly Botao _replicar = Aparencia.CriarBotao(Textos.ConfigurarParaOsDias);

        /// <summary>
        /// Com Dock a margem nao move nada: ela so guarda, ja ajustado ao DPI, onde as linhas divisorias comecam. A lista
        /// em si comeca antes, para a caixa de marcar caber sem empurrar o resto.
        /// </summary>
        private readonly Panel _lista = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.White,
            Margin = new Padding(MargemDasLinhas, 0, 0, 0)
        };

        private readonly Cartao _cartao = new Cartao
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(MargemDasCaixas, 6, 8, 10)
        };

        private readonly Label _vazio;

        public TelaDeCadastro(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IRelogio relogio,
            IMensageiro mensageiro,
            ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _relogio = relogio;

            Botao adicionar = Aparencia.CriarBotao(Textos.AdicionarHorario, EstiloDeBotao.Primario);
            adicionar.Click += (remetente, argumentos) => SeEditando(() => AbrirCadastro(null));
            _replicar.Click += (remetente, argumentos) => ReplicarParaSemana();

            FlowLayoutPanel barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 8)
            };
            barra.Controls.Add(adicionar);
            barra.Controls.Add(_replicar);
            barra.Controls.Add(new Label
            {
                Text = Textos.CadastroExplicacao,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                ForeColor = Aparencia.TextoSecundario,
                Margin = new Padding(6, 3, 3, 3)
            });

            _lista.Name = "ListaDeHorarios";
            _lista.AccessibleName = Textos.LeitorHorariosCadastrados;
            _vazio = new Label
            {
                Name = "ListaVazia",
                Text = Textos.CadastroVazio,
                AutoSize = true,
                ForeColor = Aparencia.TextoSecundario,
                Location = new Point(8 + MargemDasLinhas - MargemDasCaixas, 12)
            };

            _cartao.Controls.Add(_lista);
            Controls.Add(_cartao);
            Controls.Add(barra);

            modoEdicao.Alterado += (remetente, argumentos) =>
            {
                AplicarTrava();
                if (!modoEdicao.Ligado)
                {
                    // Marca esquecida nao pode esperar a proxima pessoa: replicar apaga ajustes.
                    VoltarAsMarcasIniciais();
                }
            };
            AplicarTrava();
            MostrarQuantidade();
        }

        internal IEnumerable<LinhaDoCadastro> Linhas
        {
            get { return _lista.Controls.OfType<LinhaDoCadastro>().OrderBy(linha => linha.Item.Horario.Inicio); }
        }

        public override void Atualizar()
        {
            IReadOnlyList<ItemDoCadastro> itens = ItemDoCadastro.Listar(_configuracaoService.Atual, _relogio.Agora);
            // Sem controle nenhum a lista nunca foi montada, e duas listas vazias passariam por iguais.
            if (_lista.Controls.Count == 0
                || !Linhas.Select(linha => linha.Item.Horario.Id).SequenceEqual(itens.Select(item => item.Horario.Id)))
            {
                RecriarLinhas(itens);
                return;
            }

            // Sem recriar: a grade grava a cada clique e os botoes daqui perderiam o foco.
            foreach (LinhaDoCadastro linha in _lista.Controls.OfType<LinhaDoCadastro>())
            {
                linha.Mostrar(itens.First(item => item.Horario.Id == linha.Item.Horario.Id));
            }
        }

        public override void Rolar(int delta)
        {
            RolagemDoPai.Mover(_lista, delta);
        }

        internal void ReplicarParaSemana()
        {
            SeEditando(() =>
            {
                List<int> marcados = Linhas.Where(linha => linha.Marcado).Select(linha => linha.Item.Horario.Id).ToList();
                AlcanceDaReplicacao alcance = null;
                if (marcados.Count == 0 || !Tentar(() => alcance = _gradeService.PreverReplicacao(marcados)))
                {
                    return;
                }

                if (alcance.Celulas.TudoTravado)
                {
                    Mensageiro.Informar(Textos.TudoTravadoNadaMudou);
                    return;
                }

                bool confirmado = Mensageiro.Confirmar(DescricaoDaReplicacao.Perguntar(alcance), Textos.Configurar);

                // De novo: a janela pode ter ido para a bandeja com a pergunta aberta.
                ResultadoDoLote resultado = null;
                if (confirmado
                    && ModoEdicao.Ligado
                    && Tentar(() => resultado = _gradeService.ReplicarParaSemana(marcados)))
                {
                    foreach (LinhaDoCadastro linha in Linhas.Where(linha => marcados.Contains(linha.Item.Horario.Id)))
                    {
                        linha.Marcado = false;
                    }

                    MostrarResultado(DescricaoDaAlteracaoDeBip.AcrescentarTravadas(
                        Textos.HorariosConfigurados, resultado));
                }
            });
        }

        internal void RestaurarPadrao(Horario horario)
        {
            SeEditando(() =>
            {
                ResultadoDoLote resultado = null;
                if (Tentar(() => resultado = _gradeService.RestaurarPadraoDoHorario(horario.Id)))
                {
                    MostrarResultado(DescricaoDaAlteracaoDeBip.AcrescentarTravadas(
                        Modelo.Preencher(Textos.HorarioSeguePadraoGlobal, horario), resultado));
                }
            });
        }

        internal void Remover(Horario horario)
        {
            SeEditando(() =>
            {
                List<DiaDaSemana> travados = ObterDiasTravados(horario.Id);
                if (travados.Count > 0)
                {
                    Mensageiro.Informar(DescricaoDeErro.DescreverTravada(horario, travados));
                    return;
                }

                bool confirmado = Mensageiro.Confirmar(
                    Modelo.Preencher(Textos.PerguntaRemoverHorario, horario), Textos.Remover);

                // De novo: a janela pode ter ido para a bandeja com a pergunta aberta.
                if (confirmado && ModoEdicao.Ligado && Tentar(() => _gradeService.RemoverHorario(horario.Id)))
                {
                    MostrarResultado(Modelo.Preencher(Textos.HorarioRemovido, horario));
                }
            });
        }

        private List<DiaDaSemana> ObterDiasTravados(int horarioId)
        {
            return Calendario.DiasDaSemana
                .Where(dia => _gradeService.ObterEstadoDaCelula(horarioId, dia)?.CadeadoFechado == true)
                .ToList();
        }

        private void VoltarAsMarcasIniciais()
        {
            foreach (LinhaDoCadastro linha in Linhas)
            {
                linha.Marcado = linha.Item.FaltaReplicar;
            }
        }

        private void MostrarQuantidade()
        {
            int marcados = Linhas.Count(linha => linha.Marcado);
            _replicar.Text = marcados == 0
                ? Textos.ConfigurarParaOsDias
                : Modelo.Preencher(Textos.ConfigurarMarcadosParaOsDias, marcados);
            _replicar.AccessibleName = _replicar.Text;
            _replicar.Enabled = marcados > 0;
        }

        private void RecriarLinhas(IReadOnlyList<ItemDoCadastro> itens)
        {
            Dictionary<int, bool> marcas = Linhas.ToDictionary(linha => linha.Item.Horario.Id, linha => linha.Marcado);
            _lista.SuspendLayout();
            foreach (Control antigo in _lista.Controls.Cast<Control>().Where(controle => controle != _vazio).ToList())
            {
                _lista.Controls.Remove(antigo);

                // Adiado: quem pediu a mudanca pode ser um botao desta linha, ainda no meio do clique.
                DescartarDepois(antigo);
            }

            _lista.Controls.Remove(_vazio);
            if (itens.Count == 0)
            {
                _lista.Controls.Add(_vazio);
            }

            // Com Dock Top, o ultimo adicionado fica em cima.
            foreach (ItemDoCadastro item in itens.Reverse())
            {
                bool marcado;
                _lista.Controls.Add(CriarLinha(
                    item, marcas.TryGetValue(item.Horario.Id, out marcado) ? marcado : item.FaltaReplicar));
            }

            AjustarOrdemDoTab(itens.Count);
            _lista.ResumeLayout(true);
            AplicarTrava();
            MostrarQuantidade();
        }

        private void AjustarOrdemDoTab(int quantidade)
        {
            foreach (LinhaDoCadastro linha in _lista.Controls.OfType<LinhaDoCadastro>())
            {
                linha.TabIndex = quantidade - _lista.Controls.GetChildIndex(linha);
            }
        }

        private void DescartarDepois(Control controle)
        {
            if (IsHandleCreated)
            {
                BeginInvoke((Action)controle.Dispose);
            }
            else
            {
                controle.Dispose();
            }
        }

        private LinhaDoCadastro CriarLinha(ItemDoCadastro item, bool marcado)
        {
            LinhaDoCadastro linha = new LinhaDoCadastro(_lista.Margin.Left - _cartao.Padding.Left);
            linha.Mostrar(item);
            linha.Marcado = marcado;
            linha.MarcacaoAlterada += (remetente, argumentos) => MostrarQuantidade();
            linha.Alterar += (remetente, argumentos) => SeEditando(() => AbrirCadastro(linha.Item.Horario));
            linha.Restaurar += (remetente, argumentos) => RestaurarPadrao(linha.Item.Horario);
            linha.Remover += (remetente, argumentos) => Remover(linha.Item.Horario);
            return linha;
        }

        private void AbrirCadastro(Horario horario)
        {
            using (DialogoDeHorario dialogo =
                new DialogoDeHorario(_gradeService, _configuracaoService, Mensageiro, horario))
            {
                MostrarDialogo(dialogo);
                if (dialogo.Gravou)
                {
                    MostrarResultado(horario == null
                        ? Textos.HorariosAdicionados
                        : DescricaoDaAlteracaoDeBip.AcrescentarTravadas(
                            Textos.HorarioAlterado, dialogo.ResultadoNosDias));
                }
            }
        }
    }
}
