using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using PadelAlarm.Infrastructure.Storage.Documentos;

namespace PadelAlarm.Infrastructure.Storage
{
    internal sealed class MigradorDeConfiguracao
    {
        public const string CampoVersao = "versao";

        private readonly int _versaoAtual;
        private readonly IReadOnlyList<IMigracaoDeConfiguracao> _migracoes;

        public MigradorDeConfiguracao(int versaoAtual, params IMigracaoDeConfiguracao[] migracoes)
        {
            _versaoAtual = versaoAtual;
            _migracoes = migracoes;
        }

        /// <summary>Cada versao nova do formato acrescenta aqui o passo que parte da anterior.</summary>
        public static MigradorDeConfiguracao CriarPadrao()
        {
            return new MigradorDeConfiguracao(ConfiguracaoDocumento.VersaoAtual, new MigracaoDaVersao1());
        }

        /// <summary>Leva o documento ate a versao atual e devolve a versao em que ele estava.</summary>
        public int Migrar(JObject documento)
        {
            int versaoOriginal = LerVersao(documento);
            if (versaoOriginal > _versaoAtual)
            {
                throw new InvalidDataException(
                    "O arquivo é da versão " + versaoOriginal + " e este app só conhece até a " + _versaoAtual + ".");
            }

            for (int versao = versaoOriginal; versao < _versaoAtual; versao++)
            {
                IMigracaoDeConfiguracao migracao = _migracoes.SingleOrDefault(item => item.VersaoDeOrigem == versao)
                    ?? throw new InvalidDataException("Não há migração a partir da versão " + versao + ".");
                migracao.Aplicar(documento);
                documento[CampoVersao] = versao + 1;
            }

            return versaoOriginal;
        }

        public bool PrecisaMigrar(int versao)
        {
            return versao < _versaoAtual;
        }

        private static int LerVersao(JObject documento)
        {
            JToken versao = documento[CampoVersao];
            if (versao == null || versao.Type != JTokenType.Integer)
            {
                throw new InvalidDataException("Falta o campo \"" + CampoVersao + "\" com um numero inteiro.");
            }

            return versao.Value<int>();
        }
    }
}
