using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Storage.Documentos;

namespace PadelAlarm.Infrastructure.Storage
{
    internal sealed class SerializadorDeConfiguracao
    {
        // Com BOM, o Bloco de Notas do Windows 7 salva de volta em UTF-8; sem ele, um som com acento sairia em ANSI.
        private static readonly Encoding Codificacao = new UTF8Encoding(true, true);

        private readonly MigradorDeConfiguracao _migrador;
        private readonly JsonSerializer _serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Formatting = Formatting.Indented
        });

        public SerializadorDeConfiguracao(MigradorDeConfiguracao migrador)
        {
            _migrador = migrador;
        }

        public byte[] Serializar(ConfiguracaoDoApp configuracao)
        {
            using (MemoryStream memoria = new MemoryStream())
            {
                using (StreamWriter escritor = new StreamWriter(memoria, Codificacao))
                {
                    _serializer.Serialize(escritor, ConversorDeDocumento.ParaDocumento(configuracao));
                }

                return memoria.ToArray();
            }
        }

        /// <summary>
        /// Lanca ConfiguracaoProtegidaException se o arquivo for de outra versao e nao puder ser lido por esta; qualquer
        /// outra excecao significa conteudo invalido.
        /// </summary>
        /// <param name="saltos">As migracoes aplicadas, em ordem; vazio se o arquivo ja estava na versao atual.</param>
        public ConfiguracaoDoApp Desserializar(byte[] conteudo, out IReadOnlyList<IMigracao> saltos)
        {
            return _migrador.Migrar(
                LerJson(conteudo),
                json => ConversorDeDocumento.ParaDominio(json.ToObject<ConfiguracaoDocumento>(_serializer)),
                out saltos);
        }

        private static JObject LerJson(byte[] conteudo)
        {
            using (StreamReader texto = new StreamReader(new MemoryStream(conteudo), Codificacao, true))
            using (JsonTextReader leitor = new JsonTextReader(texto) { DateParseHandling = DateParseHandling.None })
            {
                JObject json = JObject.Load(
                    leitor,
                    new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });

                while (leitor.Read())
                {
                    if (leitor.TokenType != JsonToken.Comment)
                    {
                        throw new InvalidDataException(Mensagens.ConteudoSobrandoNoArquivo);
                    }
                }

                return json;
            }
        }
    }
}
