namespace ExternalServiceCommunication.Routes
{
    public static class PersonRoutes
    {
        public static string Get(string name) => $"/?name={name}";
    }
}
