using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>
    /// Copia primeiro para uma subpasta, que os seletores nao listam, valida essa copia e so entao a move para a pasta
    /// de sons. Assim o que foi validado e exatamente o que vai tocar, e nunca ha arquivo pela metade na lista.
    /// </summary>
    public sealed class CadastroDeSons : ICadastroDeSons
    {
        // Dentro da pasta de sons porque mover so e atomico no mesmo volume.
        private const string PastaDeEntrada = ".entrada";
        private const string PrefixoDaCopia = "copia-";
        private const string PrefixoDoAnterior = "anterior-";

        private const int MaximoDeTentativas = 10;
        private const int ViolacaoDeCompartilhamento = 32;
        private const int ViolacaoDeTrava = 33;
        private const int ArquivoAnteriorPreso = 1175;

        private static readonly TimeSpan EsperaEntreTentativas = TimeSpan.FromMilliseconds(100);

        private readonly object _trava = new object();
        private readonly CaminhosDoApp _caminhos;

        public CadastroDeSons(CaminhosDoApp caminhos)
        {
            _caminhos = caminhos;
        }

        private string Entrada
        {
            get { return Path.Combine(_caminhos.PastaSons, PastaDeEntrada); }
        }

        public Task<ResultadoDoCadastroDeSom> AdicionarAsync(string arquivoDeOrigem, AcaoParaNomeExistente acao)
        {
            // Task.Run tira a decodificacao da thread da UI e a leva para MTA, como na hora do bip.
            return Task.Run(() =>
            {
                lock (_trava)
                {
                    return AdicionarSemLancar(arquivoDeOrigem, acao);
                }
            });
        }

        private ResultadoDoCadastroDeSom AdicionarSemLancar(string origem, AcaoParaNomeExistente acao)
        {
            try
            {
                return Adicionar(origem, acao);
            }
            catch (SomRecusadoException recusa)
            {
                return ResultadoDoCadastroDeSom.Recusado(recusa.Motivo, recusa.Message);
            }
            catch (Exception excecao) when (excecao is IOException || excecao is UnauthorizedAccessException)
            {
                return ResultadoDoCadastroDeSom.Recusado(
                    MotivoDaRecusaDeSom.FalhaDeAcesso,
                    "Não foi possível copiar o arquivo para a pasta de sons. Se ele estiver aberto em outro programa, "
                        + "feche e tente de novo. Detalhe do Windows: " + excecao.Message);
            }
        }

        private ResultadoDoCadastroDeSom Adicionar(string origem, AcaoParaNomeExistente acao)
        {
            if (!File.Exists(origem))
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.ArquivoNaoEncontrado,
                    "O arquivo escolhido não foi encontrado. Se ele estava em um pendrive, confira se o pendrive "
                        + "continua conectado.");
            }

            string nome = Path.GetFileName(origem);
            ValidadorDeSom.ValidarExtensao(nome);
            ValidadorDeSom.ValidarTamanho(nome, new FileInfo(origem).Length);

            string existente = ObterNomeExistente(nome);
            if (existente != null && EhOMesmoArquivo(origem, Path.Combine(_caminhos.PastaSons, existente)))
            {
                ValidadorDeSom.ValidarConteudo(origem, nome);
                return ResultadoDoCadastroDeSom.Adicionado(existente);
            }

            string copia = Path.Combine(
                Entrada, PrefixoDaCopia + Guid.NewGuid().ToString("N") + Path.GetExtension(nome));
            try
            {
                PrepararEntrada();
                Copiar(origem, copia);
                ValidadorDeSom.ValidarConteudo(copia, nome);
                return Publicar(copia, nome, existente, acao);
            }
            finally
            {
                LimparEntrada();
            }
        }

        private ResultadoDoCadastroDeSom Publicar(
            string copia,
            string nome,
            string existente,
            AcaoParaNomeExistente acao)
        {
            if (existente == null)
            {
                return Mover(copia, nome);
            }

            switch (acao)
            {
                case AcaoParaNomeExistente.Substituir:
                    Substituir(copia, existente);
                    return ResultadoDoCadastroDeSom.Adicionado(existente);
                case AcaoParaNomeExistente.Renomear:
                    return Mover(copia, SugerirNomeLivre(nome));
                default:
                    string sugerido = SugerirNomeLivre(nome);
                    return ResultadoDoCadastroDeSom.NomeJaExiste(
                        existente,
                        sugerido,
                        "Já existe um som chamado \"" + existente + "\". Você pode substituir o som atual ou guardar o "
                            + "novo com o nome \"" + sugerido + "\".");
            }
        }

        private ResultadoDoCadastroDeSom Mover(string copia, string nome)
        {
            Tentar(() => File.Move(copia, Path.Combine(_caminhos.PastaSons, nome)));
            return ResultadoDoCadastroDeSom.Adicionado(nome);
        }

        private void Substituir(string copia, string existente)
        {
            string destino = Path.Combine(_caminhos.PastaSons, existente);
            string anterior = Path.Combine(
                Entrada, PrefixoDoAnterior + Guid.NewGuid().ToString("N") + Path.GetExtension(existente));
            try
            {
                Tentar(() => File.Replace(copia, destino, anterior, true));
            }
            catch (IOException excecao) when (EstaEmUso(excecao))
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.SomEmUso,
                    "O som \"" + existente + "\" está em uso agora e não pôde ser substituído. O som antigo continua "
                        + "valendo. Espere ele terminar de tocar e tente de novo.");
            }
            finally
            {
                // O File.Replace pode falhar depois de ja ter tirado o som anterior do lugar.
                if (!File.Exists(destino) && File.Exists(anterior))
                {
                    File.Move(anterior, destino);
                }
            }

            ApagarSePuder(anterior);
        }

        private string ObterNomeExistente(string nome)
        {
            if (!Directory.Exists(_caminhos.PastaSons))
            {
                return null;
            }

            // O nome como esta no disco, com as maiusculas dele, para bater com o item do seletor.
            return Directory.EnumerateFiles(_caminhos.PastaSons)
                .Select(Path.GetFileName)
                .FirstOrDefault(existente => string.Equals(existente, nome, StringComparison.OrdinalIgnoreCase));
        }

        private string SugerirNomeLivre(string nome)
        {
            string semExtensao = Path.GetFileNameWithoutExtension(nome);
            string extensao = Path.GetExtension(nome);
            for (int numero = 2; ; numero++)
            {
                string candidato = semExtensao + " (" + numero + ")" + extensao;
                if (!File.Exists(Path.Combine(_caminhos.PastaSons, candidato)))
                {
                    return candidato;
                }
            }
        }

        private void PrepararEntrada()
        {
            Directory.CreateDirectory(Entrada);

            // Sobras de uma queda de energia. As "anterior-" ficam: podem ser a unica copia de um som.
            foreach (string sobra in Directory.GetFiles(Entrada, PrefixoDaCopia + "*"))
            {
                ApagarSePuder(sobra);
            }
        }

        private void LimparEntrada()
        {
            try
            {
                foreach (string copia in Directory.GetFiles(Entrada, PrefixoDaCopia + "*"))
                {
                    ApagarSePuder(copia);
                }

                if (!Directory.EnumerateFileSystemEntries(Entrada).Any())
                {
                    Directory.Delete(Entrada);
                }
            }
            catch (Exception excecao) when (excecao is IOException || excecao is UnauthorizedAccessException)
            {
                // O resultado ja esta decidido, e a subpasta que sobra nao aparece nos seletores.
            }
        }

        private static void Copiar(string origem, string copia)
        {
            // Pelo conteudo, e nao com File.Copy, para nao herdar o "somente leitura" de um CD ou pendrive.
            using (FileStream leitura = new FileStream(origem, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (FileStream escrita = new FileStream(copia, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                leitura.CopyTo(escrita);

                // Sem forcar ao disco, uma queda de energia deixaria o nome certo com o conteudo pela metade.
                escrita.Flush(true);
            }
        }

        private static bool EhOMesmoArquivo(string primeiro, string segundo)
        {
            return string.Equals(
                Path.GetFullPath(primeiro), Path.GetFullPath(segundo), StringComparison.OrdinalIgnoreCase);
        }

        private static bool EstaEmUso(IOException excecao)
        {
            int codigo = excecao.HResult & 0xFFFF;
            return codigo == ViolacaoDeCompartilhamento
                || codigo == ViolacaoDeTrava
                || codigo == ArquivoAnteriorPreso;
        }

        private static void ApagarSePuder(string arquivo)
        {
            try
            {
                File.Delete(arquivo);
            }
            catch (Exception excecao) when (excecao is IOException || excecao is UnauthorizedAccessException)
            {
                // Fica na subpasta de entrada, fora da lista de sons.
            }
        }

        private static void Tentar(Action operacao)
        {
            for (int tentativa = 1; ; tentativa++)
            {
                try
                {
                    operacao();
                    return;
                }
                catch (IOException excecao) when (EstaEmUso(excecao) && tentativa < MaximoDeTentativas)
                {
                    // Antivirus e indexador seguram por instantes um arquivo recem-gravado.
                    Thread.Sleep(EsperaEntreTentativas);
                }
            }
        }
    }
}
