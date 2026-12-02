using FinalProject.DAL;
using FinalProject.BL;
using Newtonsoft.Json;
using System.Net.Http;
using System;
using System.Globalization;

public static class ArticleManager
{
    // NewsAPI key lives in appsettings.Secrets.json (not uploaded to GitHub)
    private static readonly string NewsApiKey = FinalProject.AppConfig.Settings["NewsApi:ApiKey"] ?? "";

    //Import News from api (manual import from the Import page)
    public static void ImportFromNewsApi(string source)
    {
        // Dates are computed relative to today (NewsAPI's free plan only allows the last month)
        string yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        string lastWeek = DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd");

        string url = source switch
        {
            "apple" => $"https://newsapi.org/v2/everything?q=apple&from={yesterday}&sortBy=popularity&apiKey={NewsApiKey}",
            "tesla" => $"https://newsapi.org/v2/everything?q=tesla&from={lastWeek}&sortBy=publishedAt&apiKey={NewsApiKey}",
            "business" => $"https://newsapi.org/v2/top-headlines?country=us&category=business&apiKey={NewsApiKey}",
            "techcrunch" => $"https://newsapi.org/v2/top-headlines?sources=techcrunch&apiKey={NewsApiKey}",
            "wallstreet" => $"https://newsapi.org/v2/everything?domains=wsj.com&from={yesterday}&sortBy=publishedAt&apiKey={NewsApiKey}",
            _ => throw new ArgumentException("Invalid source")
        };

        if (ImportFromUrl(url) >= 0)
            DBservices.InsertNewsPullLog();
    }

    // Automatic daily import: top headlines for each category.
    // Returns how many new articles were inserted and whether at least one request succeeded.
    public static (int inserted, bool anySucceeded) ImportDailyNews(string country, IEnumerable<string> categories, int pageSize = 20)
    {
        int total = 0;
        bool anySucceeded = false;

        foreach (string category in categories)
        {
            string url = $"https://newsapi.org/v2/top-headlines?country={country}&category={category}&pageSize={pageSize}&apiKey={NewsApiKey}";
            int count = ImportFromUrl(url);
            if (count >= 0)
            {
                anySucceeded = true;
                total += count;
            }
        }

        if (anySucceeded)
            DBservices.InsertNewsPullLog();

        return (total, anySucceeded);
    }

    // Deletes articles published before the cutoff (articles saved by users are kept).
    public static int DeleteOldArticles(DateTime cutoffUtc)
    {
        return DBservices.DeleteArticlesOlderThan(cutoffUtc);
    }

    // Fetches one NewsAPI url and inserts its articles.
    // Returns the number of articles processed, or -1 if the request failed.
    private static int ImportFromUrl(string url)
    {
        using (HttpClient client = new HttpClient())
        {
            client.DefaultRequestHeaders.Add("User-Agent", "MyFinalProjectApp");
            var response = client.GetAsync(url).Result;
            var json = response.Content.ReadAsStringAsync().Result;

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"❌ NewsAPI error ({(int)response.StatusCode}): {json}");
                return -1;
            }

            // Keep dates as the original ISO text ("2026-12-01T02:06:00Z") so they are parsed
            // the same way on every computer, regardless of the Windows language settings
            dynamic data = JsonConvert.DeserializeObject(json, new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
            int count = 0;

            if (data != null && data.articles != null)
            {
                foreach (var article in data.articles)
                {
                    string title = article.title != null ? (string)article.title : "";

                    // NewsAPI returns placeholders for removed articles
                    if (string.IsNullOrWhiteSpace(title) || title == "[Removed]")
                        continue;

                    DateTime publishedAt;
                    try
                    {
                        string rawDate = (string)article.publishedAt;
                        publishedAt = DateTime.Parse(rawDate, CultureInfo.InvariantCulture,
                            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                    }
                    catch
                    {
                        publishedAt = DateTime.UtcNow;
                    }

                    Article a = new Article
                    {
                        Title = title,
                        Description = article.description != null ? (string)article.description : "",
                        Url = article.url != null ? (string)article.url : "",
                        UrlToImage = article.urlToImage != null ? (string)article.urlToImage : "",
                        PublishedAt = publishedAt,
                        Content = article.content != null ? (string)article.content : "",
                        Author = article.author != null ? (string)article.author : "",
                        Source = new Source
                        {
                            Name = article.source != null && article.source.name != null ? (string)article.source.name : ""
                        }
                    };

                    try
                    {
                        // Skip articles we already have (same link) - InsertArticleSP only checks Title + PublishedAt
                        if (!string.IsNullOrEmpty(a.Url) && DBservices.ArticleUrlExists(a.Url))
                            continue;

                        DBservices.InsertArticleToDB(a);
                        count++;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Error inserting article: {a.Title}\n{ex.Message}");
                    }
                }
            }

            return count;
        }
    }

    public static int GetNewsPullCount()
    {
        return DBservices.GetNewsPullCount();
    }

}
