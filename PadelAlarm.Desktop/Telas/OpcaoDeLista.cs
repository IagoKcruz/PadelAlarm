namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Item de ComboBox: o que aparece e o valor que vai para a configuracao.</summary>
    internal sealed class OpcaoDeLista
    {
        public OpcaoDeLista(string valor, string texto)
        {
            Valor = valor;
            Texto = texto;
        }

        public string Valor { get; }

        public string Texto { get; }

        public override string ToString()
        {
            return Texto;
        }
    }
}
