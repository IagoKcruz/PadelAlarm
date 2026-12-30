using System;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Core.Domain
{
    /// <summary>Tudo o que vai para o config.json. Imutavel, para a UI e o agendador lerem de threads diferentes.</summary>
    public sealed class ConfiguracaoDoApp
    {
        public ConfiguracaoDoApp()
            : this(new ConfiguracaoBip(), new GradeSemanal(), new ConfiguracaoDeAudio())
        {
        }

        public ConfiguracaoDoApp(ConfiguracaoBip padraoGlobal, GradeSemanal grade, ConfiguracaoDeAudio audio)
        {
            PadraoGlobal = padraoGlobal ?? throw new ArgumentNullException(nameof(padraoGlobal));
            Grade = RegraDoCadeado.CompletarTravadas(
                PadraoGlobal, grade ?? throw new ArgumentNullException(nameof(grade)));
            Audio = audio ?? throw new ArgumentNullException(nameof(audio));
        }

        public ConfiguracaoBip PadraoGlobal { get; }

        public GradeSemanal Grade { get; }

        public ConfiguracaoDeAudio Audio { get; }

        public ConfiguracaoDoApp ComPadraoGlobal(ConfiguracaoBip padraoGlobal)
        {
            return new ConfiguracaoDoApp(padraoGlobal, Grade, Audio);
        }

        public ConfiguracaoDoApp ComGrade(GradeSemanal grade)
        {
            return new ConfiguracaoDoApp(PadraoGlobal, grade, Audio);
        }

        public ConfiguracaoDoApp ComAudio(ConfiguracaoDeAudio audio)
        {
            return new ConfiguracaoDoApp(PadraoGlobal, Grade, audio);
        }
    }
}
