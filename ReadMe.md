# NewsSocial – Social News Website

NewsSocial is a news website built with C# and .NET that simulates a social media experience.
Users can read the latest news, like, comment, share posts, add friends, and get AI-generated summaries of articles.

![screenshot](./screenshot3.png)

## Features

- **Fresh news every day** – the server pulls the latest headlines from NewsAPI automatically (every 3 hours) and removes articles older than 24 hours
- Display news articles with images and content
- Like, comment, and share posts
- Add and manage friends, block users, report posts
- User authentication & simple profiles
- **AI article summaries** (OpenAI) – one-paragraph summary plus the article's general stance
- **Voice search** – speak your search, transcribed by OpenAI Whisper
- Admin dashboard – users, daily logins, saved-article stats, restore deleted articles
- Responsive design for desktop & mobile

## Tech Stack

- **Backend:** C#, ASP.NET Core (.NET 6) Web API
- **Frontend:** HTML, CSS, JavaScript, jQuery
- **Database:** SQL Server
- **Realtime / comments:** Firebase Firestore
- **External APIs:** NewsAPI, OpenAI

## Project Structure

```
FinalProject/                  Server (ASP.NET Core Web API)
├── BL/                        Business logic (Article, User, ArticleManager...)
├── Controllers/               API endpoints
├── DAL/DBservices.cs          Database access (SQL Server)
├── Services/DailyNewsService  Background job: daily news import + cleanup
├── appsettings.json           General settings
└── appsettings.Secrets.example.json   Template for keys & connection string
finalProjectClient/            Client (HTML / CSS / JS)
```

## Getting Started

### 1. Requirements

- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) or newer
- A SQL Server database
- API keys: [NewsAPI](https://newsapi.org) and [OpenAI](https://platform.openai.com/api-keys)

### 2. Add your keys

Keys and passwords are **not** stored in the repository.
In the `FinalProject` folder, copy the template and fill in your values:

```
cp appsettings.Secrets.example.json appsettings.Secrets.json
```

```json
{
  "OpenAI":  { "ApiKey": "YOUR-OPENAI-KEY" },
  "NewsApi": { "ApiKey": "YOUR-NEWSAPI-KEY" },
  "ConnectionStrings": { "myProjDB": "Data Source=...;Initial Catalog=...;User ID=...;Password=..." }
}
```

`appsettings.Secrets.json` is listed in `.gitignore`, so it never gets uploaded.

### 3. Run the server

```
cd FinalProject
dotnet run --launch-profile FinalProject
```

The API runs at `https://localhost:7122`. API docs (Swagger): <https://localhost:7122/swagger>

Or open `FinalProject.sln` in Visual Studio, choose the **FinalProject** profile and press F5.

> On first run you may need to trust the local HTTPS certificate: `dotnet dev-certs https --trust`

### 4. Open the website

Open `finalProjectClient/login.html` in the browser (for example with VS Code's Live Server).

## Daily News Settings

The automatic news update is configured in `FinalProject/appsettings.json`:

```json
"NewsSync": {
  "Enabled": true,
  "IntervalHours": 3,
  "KeepHours": 24,
  "Country": "us",
  "PageSize": 20,
  "Categories": [ "general", "business", "technology", "science", "health", "sports", "entertainment" ]
}
```

| Setting | Meaning |
|---|---|
| `Enabled` | Turn the automatic update on / off |
| `IntervalHours` | How often to pull new headlines |
| `KeepHours` | Articles older than this are deleted (articles saved by users are kept) |
| `PageSize` | Articles per category in each pull |
| `Categories` | NewsAPI categories to pull |

The free NewsAPI plan allows 100 requests per day — the default settings use about 56.
