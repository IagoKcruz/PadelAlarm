using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Storage.Documentos;

namespace PadelAlarm.Infrastructure.Storage
{
    internal sealed class MigradorDeConfiguracao
    {
        public const string CampoDaVersao = "versaoDoEsquema";

        /// <summary>Nome do campo nos formatos 1 e 2.</summary>
        public const string CampoAntigoDaVersao = "versao";

        private readonly int _versaoAtual;
        private readonly IReadOnlyList<IMigracao> _migracoes;

        public MigradorDeConfiguracao(int versaoAtual, params IMigracao[] migracoes)
        {
            _versaoAtual = versaoAtual;
            _migracoes = migracoes;
        }

        public IReadOnlyList<IMigracao> Migracoes
        {
            get { return _migracoes; }
        }

        /// <summary>Cada versao nova do formato acrescenta aqui o salto que parte da anterior.</summary>
        public static MigradorDeConfiguracao CriarPadrao()
        {
            return new MigradorDeConfiguracao(
                ConfiguracaoDocumento.VersaoAtual, new Migracao1Para2(), new Migracao2Para3());
        }

        /// <summary>
        /// Leva o documento ate a versao atual, um salto por vez, e o interpreta. Devolve tambem os saltos dados.
        /// </summary>
        /// <exception cref="ConfiguracaoProtegidaException">
        /// O arquivo e mais novo que o programa, ou e antigo e nao pode ser convertido.
        /// </exception>
        public T Migrar<T>(JObject documento, Func<JObject, T> interpretar, out IReadOnlyList<IMigracao> saltos)
        {
            int versaoOriginal = LerVersao(documento);
            if (versaoOriginal > _versaoAtual)
            {
                throw new ConfiguracaoProtegidaException(
                    Modelo.Preencher(Mensagens.ConfiguracaoDeVersaoMaisNova, versaoOriginal, _versaoAtual));
            }

            if (versaoOriginal == _versaoAtual)
            {
                saltos = Array.Empty<IMigracao>();
                return interpretar(documento);
            }

            try
            {
                saltos = AplicarEmCadeia(documento, versaoOriginal);

                // Dentro do try: um resultado que nao se deixa ler tambem e falha da conversao, e nao arquivo com defeito.
                return interpretar(documento);
            }
            catch (Exception excecao)
            {
                throw new ConfiguracaoProtegidaException(
                    Modelo.Preencher(Mensagens.ConfiguracaoNaoConvertida, versaoOriginal, _versaoAtual), excecao);
            }
        }

        private static int LerVersao(JObject documento)
        {
            JToken versao = documento[CampoDaVersao] ?? documento[CampoAntigoDaVersao];
            if (versao == null || versao.Type != JTokenType.Integer)
            {
                throw new InvalidDataException(Modelo.Preencher(Mensagens.VersaoAusenteNoArquivo, CampoDaVersao));
            }

            return versao.Value<int>();
        }

        private static void GravarVersao(JObject documento, int versao)
        {
            documento[documento[CampoDaVersao] == null ? CampoAntigoDaVersao : CampoDaVersao] = versao;
        }

        private List<IMigracao> AplicarEmCadeia(JObject documento, int versaoOriginal)
        {
            List<IMigracao> saltos = new List<IMigracao>();
            for (int versao = versaoOriginal; versao < _versaoAtual; versao++)
            {
                IMigracao migracao = _migracoes.SingleOrDefault(item => item.De == versao && item.Para == versao + 1)
                    ?? throw new InvalidDataException(Modelo.Preencher(Mensagens.MigracaoInexistente, versao));
                migracao.Aplicar(documento);
                GravarVersao(documento, migracao.Para);
                saltos.Add(migracao);
            }

            return saltos;
        }
    }
}
