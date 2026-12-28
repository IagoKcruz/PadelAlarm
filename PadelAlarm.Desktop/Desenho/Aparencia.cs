using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;

namespace PadelAlarm.Desktop.Desenho
{
    internal static class Aparencia
    {
        /// <summary>Tamanho medio da Segoe UI 9 a 96 DPI, base de todas as medidas em pixels das telas.</summary>
        public static readonly SizeF DimensoesDaFonte = new SizeF(7F, 15F);

        public static readonly Color Fundo = Color.FromArgb(246, 248, 250);
        public static readonly Color Texto = Color.FromArgb(15, 23, 42);
        public static readonly Color TextoSecundario = Color.FromArgb(91, 105, 125);
        public static readonly Color Linha = Color.FromArgb(226, 232, 240);
        public static readonly Color Contorno = Color.FromArgb(203, 213, 225);
        public static readonly Color FundoSuave = Color.FromArgb(241, 245, 249);

        public static readonly Color Ligado = Color.FromArgb(5, 135, 95);
        public static readonly Color LigadoSobMouse = Color.FromArgb(4, 112, 79);
        public static readonly Color FundoLigado = Color.FromArgb(230, 247, 240);
        public static readonly Color FundoDeHoje = Color.FromArgb(246, 252, 249);

        public static readonly Color Travado = Color.FromArgb(217, 72, 15);
        public static readonly Color FundoTravado = Color.FromArgb(255, 237, 213);
        public static readonly Color BordaTravada = Color.FromArgb(251, 176, 104);
        public static readonly Color Destravado = Color.FromArgb(166, 178, 195);

        public static readonly Color FundoTemporario = Color.FromArgb(236, 244, 255);
        public static readonly Color BordaTemporaria = Color.FromArgb(182, 210, 250);
        public static readonly Color TextoTemporario = Color.FromArgb(37, 88, 190);

        public static readonly Color FundoDeAviso = Color.FromArgb(255, 249, 230);
        public static readonly Color BordaDeAviso = Color.FromArgb(247, 219, 140);
        public static readonly Color TextoDeAviso = Color.FromArgb(133, 77, 14);

        public static readonly Color Perigo = Color.FromArgb(200, 30, 30);
        public static readonly Color FundoDePerigo = Color.FromArgb(254, 238, 238);

        /// <summary>Marca do horario proprio de um dia; nenhuma outra marca da grade usa violeta.</summary>
        public static readonly Color Proprio = Color.FromArgb(109, 40, 217);

        /// <summary>Exclusivo do Modo Edicao, para ele ser reconhecido de longe.</summary>
        public static readonly Color Edicao = Color.FromArgb(250, 204, 21);
        public static readonly Color EdicaoSobMouse = Color.FromArgb(253, 224, 71);
        public static readonly Color TextoSobreEdicao = Color.FromArgb(66, 32, 6);

        public static Font CriarFonte()
        {
            return new Font("Segoe UI", 9F);
        }

        /// <summary>A Semibold ja vem no Windows 7.</summary>
        public static Font CriarFonteForte(float tamanho)
        {
            return new Font("Segoe UI Semibold", tamanho);
        }

        /// <param name="nome">Nome para UI Automation; sem ele vale o texto do botao.</param>
        public static Botao CriarBotao(
            string texto,
            EstiloDeBotao estilo = EstiloDeBotao.Secundario,
            string nome = null)
        {
            return new Botao
            {
                Text = texto,
                Name = Identificador.Criar(nome ?? texto),
                AccessibleName = nome ?? texto,
                Estilo = estilo,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(estilo == EstiloDeBotao.Navegacao ? 0 : 84, 32),
                Padding = new Padding(13, 7, 13, 7),
                Margin = new Padding(0, 3, 8, 3)
            };
        }

        public static ContextMenuStrip CriarMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip
            {
                Renderer = new RenderizadorDeMenu(),
                ShowImageMargin = false,
                BackColor = Color.White,
                ForeColor = Texto,
                Font = CriarFonte()
            };
            menu.ItemAdded += (remetente, argumentos) =>
            {
                if (argumentos.Item is ToolStripMenuItem)
                {
                    argumentos.Item.Padding = new Padding(4, 5, 4, 5);
                }
            };
            return menu;
        }
    }
}
