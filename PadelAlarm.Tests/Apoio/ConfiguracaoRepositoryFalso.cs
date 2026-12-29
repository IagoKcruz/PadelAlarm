using System;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Tests.Apoio
{
    public sealed class ConfiguracaoRepositoryFalso : IConfiguracaoRepository
    {
        public ConfiguracaoDoApp Gravada { get; private set; } = new ConfiguracaoDoApp();

        public int QuantidadeDeGravacoes { get; private set; }

        public Exception FalhaAoSalvar { get; set; }

        public bool ArquivoProtegido { get; private set; }

        public string AvisoDeLeitura { get; set; }

        public void Proteger()
        {
            ArquivoProtegido = true;
            FalhaAoSalvar = new ConfiguracaoProtegidaException("protegido");
        }

        public ConfiguracaoDoApp Carregar()
        {
            return Gravada;
        }

        public void Salvar(ConfiguracaoDoApp configuracao)
        {
            if (FalhaAoSalvar != null)
            {
                throw FalhaAoSalvar;
            }

            Gravada = configuracao;
            QuantidadeDeGravacoes++;
        }
    }
}
