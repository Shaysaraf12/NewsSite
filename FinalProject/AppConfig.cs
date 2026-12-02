namespace FinalProject
{
    // One place that loads the app settings.
    // appsettings.Secrets.json (keys, passwords) stays only on this computer - it is in .gitignore.
    public static class AppConfig
    {
        public static readonly IConfiguration Settings = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Secrets.json", optional: true)
            .Build();
    }
}
