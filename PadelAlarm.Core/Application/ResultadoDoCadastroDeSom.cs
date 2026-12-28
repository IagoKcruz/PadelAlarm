namespace PadelAlarm.Core.Application
{
    public sealed class ResultadoDoCadastroDeSom
    {
        private ResultadoDoCadastroDeSom(
            SituacaoDoCadastroDeSom situacao,
            string nome,
            string nomeSugerido,
            MotivoDaRecusaDeSom? motivo,
            string mensagem)
        {
            Situacao = situacao;
            Nome = nome;
            NomeSugerido = nomeSugerido;
            Motivo = motivo;
            Mensagem = mensagem;
        }

        public SituacaoDoCadastroDeSom Situacao { get; }

        /// <summary>
        /// Nome na pasta de sons, igual ao que IAudioService.ListarSons devolve: o som adicionado ou, em NomeJaExiste,
        /// o que ja estava la. Null quando recusado.
        /// </summary>
        public string Nome { get; }

        /// <summary>So em NomeJaExiste: o nome livre que Renomear usaria agora.</summary>
        public string NomeSugerido { get; }

        /// <summary>So em Recusado.</summary>
        public MotivoDaRecusaDeSom? Motivo { get; }

        /// <summary>Texto para mostrar ao usuario. Null quando adicionado.</summary>
        public string Mensagem { get; }

        public static ResultadoDoCadastroDeSom Adicionado(string nome)
        {
            return new ResultadoDoCadastroDeSom(SituacaoDoCadastroDeSom.Adicionado, nome, null, null, null);
        }

        public static ResultadoDoCadastroDeSom Recusado(MotivoDaRecusaDeSom motivo, string mensagem)
        {
            return new ResultadoDoCadastroDeSom(SituacaoDoCadastroDeSom.Recusado, null, null, motivo, mensagem);
        }

        public static ResultadoDoCadastroDeSom NomeJaExiste(string nome, string nomeSugerido, string mensagem)
        {
            return new ResultadoDoCadastroDeSom(
                SituacaoDoCadastroDeSom.NomeJaExiste, nome, nomeSugerido, null, mensagem);
        }
    }
}
