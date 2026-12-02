namespace FinalProject.Services
{
    // Background job: pulls fresh headlines from NewsAPI on startup and every few hours,
    // then removes articles older than the retention window (articles saved by users are kept).
    public class DailyNewsService : BackgroundService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<DailyNewsService> _logger;

        public DailyNewsService(IConfiguration config, ILogger<DailyNewsService> logger)
        {
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_config.GetValue("NewsSync:Enabled", true))
            {
                _logger.LogInformation("NewsSync is disabled in appsettings.json");
                return;
            }

            // Let the web server finish starting before the first (slow) import
            await Task.Yield();

            double intervalHours = _config.GetValue("NewsSync:IntervalHours", 3.0);
            using var timer = new PeriodicTimer(TimeSpan.FromHours(intervalHours));

            do
            {
                try
                {
                    RunOnce();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "NewsSync run failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private void RunOnce()
        {
            string country = _config.GetValue("NewsSync:Country", "us");
            string[] categories = _config.GetSection("NewsSync:Categories").Get<string[]>()
                                  ?? new[] { "general", "business", "technology", "science", "health", "sports", "entertainment" };
            double keepHours = _config.GetValue("NewsSync:KeepHours", 24.0);

            var (inserted, anySucceeded) = ArticleManager.ImportDailyNews(country, categories, _config.GetValue("NewsSync:PageSize", 20));
            _logger.LogInformation("NewsSync: {Inserted} articles imported", inserted);

            // Only clean up if the import actually worked, so the site never ends up empty
            // because NewsAPI was down or the daily request quota ran out.
            if (anySucceeded)
            {
                int deleted = ArticleManager.DeleteOldArticles(DateTime.UtcNow.AddHours(-keepHours));
                _logger.LogInformation("NewsSync: {Deleted} old articles deleted", deleted);
            }
        }
    }
}
