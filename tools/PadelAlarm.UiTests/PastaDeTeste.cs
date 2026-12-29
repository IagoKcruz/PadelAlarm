using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.UiTests
{
    /// <summary>Copia isolada do app: exe, config.json, sons e logs de um roteiro so.</summary>
    internal sealed class PastaDeTeste
    {
        public static readonly string[] Dias = { "segunda", "terca", "quarta", "quinta", "sexta", "sabado", "domingo" };

        private static readonly string[] Periodos =
        {
            "06:00-07:15", "07:15-08:30", "08:30-09:45", "10:45-12:00", "12:00-13:15", "13:15-14:30",
            "14:30-15:45", "16:45-18:00", "18:00-19:15", "19:15-20:30", "20:30-21:45", "21:45-23:00"
        };

        public PastaDeTeste(string origemDoApp, string caminho)
        {
            // Recusar pasta existente impede apontar, por engano, para um config.json de verdade.
            if (Directory.Exists(caminho))
            {
                throw new InvalidOperationException("A pasta de teste ja existe: " + caminho);
            }

            Caminho = caminho;
            Directory.CreateDirectory(Path.Combine(caminho, "sons"));
            Directory.CreateDirectory(Entrada);
            Directory.CreateDirectory(Capturas);
            foreach (string arquivo in Directory.GetFiles(origemDoApp)
                .Where(arquivo => new[] { ".exe", ".dll", ".config" }.Contains(Path.GetExtension(arquivo))))
            {
                File.Copy(arquivo, Path.Combine(caminho, Path.GetFileName(arquivo)));
            }

            GeradorDeWav.Gravar(Path.Combine(caminho, "sons", "bip-simples.wav"), 0.3);
            GeradorDeWav.Gravar(Path.Combine(caminho, "sons", "gongo.wav"), 0.3);
        }

        public string Caminho { get; }

        public string Executavel
        {
            get { return Path.Combine(Caminho, "PadelAlarm.Desktop.exe"); }
        }

        public string Configuracao
        {
            get { return Path.Combine(Caminho, "config.json"); }
        }

        /// <summary>Arquivos que o roteiro oferece ao "Adicionar som".</summary>
        public string Entrada
        {
            get { return Path.Combine(Caminho, "entrada"); }
        }

        public string Capturas
        {
            get { return Path.Combine(Caminho, "capturas"); }
        }

        public static JObject CriarConfiguracao(params string[] periodos)
        {
            string[] escolhidos = periodos.Length == 0 ? Periodos : periodos;
            return new JObject
            {
                ["versaoDoEsquema"] = 3,
                ["padraoGlobal"] = new JObject
                {
                    ["preFinalLigado"] = true,
                    ["finalLigado"] = true,
                    ["minutosPreFinal"] = 10,
                    ["somPreFinal"] = "bip-simples.wav",
                    ["somFinal"] = "gongo.wav"
                },
                ["audio"] = new JObject
                {
                    ["volumeMusica"] = VolumeDoChrome.LerOuCheio(),
                    ["dispositivoMusicaId"] = null,
                    ["dispositivoBipId"] = null
                },
                ["horarios"] = new JArray(escolhidos.Select((periodo, indice) => new JObject
                {
                    ["id"] = indice + 1,
                    ["inicio"] = periodo.Split('-')[0],
                    ["fim"] = periodo.Split('-')[1],
                    ["preFinalLigado"] = null,
                    ["finalLigado"] = null,
                    ["minutosPreFinal"] = null,
                    ["dias"] = new JObject(Dias.Select(dia =>
                        new JProperty(dia, new JObject { ["cadeadoFechado"] = false })))
                }))
            };
        }

        public void Gravar(JObject configuracao)
        {
            File.WriteAllText(Configuracao, configuracao.ToString());
        }

        public JObject Ler()
        {
            // A gravacao do app troca o arquivo inteiro; por um instante ele pode nao estar la.
            JObject lido = null;
            Espera.Ate(() =>
            {
                try
                {
                    using (JsonTextReader leitor = new JsonTextReader(new StringReader(File.ReadAllText(Configuracao))))
                    {
                        leitor.DateParseHandling = DateParseHandling.None;
                        lido = JObject.Load(leitor);
                    }

                    return true;
                }
                catch (IOException)
                {
                    return false;
                }
            });
            return lido;
        }

        public JToken LerHorario(int id)
        {
            return Ler()["horarios"].First(horario => (int)horario["id"] == id);
        }

        public JToken LerCelula(int id, string dia)
        {
            return LerHorario(id)["dias"][dia];
        }

        public string LerLog()
        {
            string pasta = Path.Combine(Caminho, "logs");
            return Directory.Exists(pasta)
                ? string.Concat(Directory.GetFiles(pasta).OrderBy(arquivo => arquivo).Select(File.ReadAllText))
                : string.Empty;
        }
    }
}
