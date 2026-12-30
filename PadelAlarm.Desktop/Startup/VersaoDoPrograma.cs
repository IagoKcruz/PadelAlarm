namespace PadelAlarm.Desktop.Startup
{
    internal static class VersaoDoPrograma
    {
        /// <summary>
        /// Vem da tag do git, pelo -p:Version do empacotamento. A InformationalVersion traria o codigo do commit junto.
        /// </summary>
        public static string Numero
        {
            get { return typeof(VersaoDoPrograma).Assembly.GetName().Version.ToString(3); }
        }
    }
}
