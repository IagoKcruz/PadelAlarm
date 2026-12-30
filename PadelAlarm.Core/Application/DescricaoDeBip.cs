using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Texto do bip para o log, com os nomes que o Iago usa.</summary>
    public static class DescricaoDeBip
    {
        public static string Descrever(Bip bip)
        {
            return Modelo.Preencher(
                bip.Tipo == TipoBip.PreFinal ? Mensagens.BipPreFinalDoHorario : Mensagens.BipFinalDoHorario, bip.Horario);
        }
    }
}
