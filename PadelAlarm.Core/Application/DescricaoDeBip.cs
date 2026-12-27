using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Texto do bip para o log, com os nomes que o Iago usa.</summary>
    public static class DescricaoDeBip
    {
        public static string Descrever(Bip bip)
        {
            string nome = bip.Tipo == TipoBip.PreFinal ? "pre-final de quadra" : "final de quadra";
            return nome + " do horario " + bip.Horario;
        }
    }
}
