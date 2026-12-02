var builder = WebApplication.CreateBuilder(args);

// Keys and passwords - local file only, listed in .gitignore
builder.Configuration.AddJsonFile("appsettings.Secrets.json", optional: true);



// Add services to the container.

builder.Services.AddControllers();

// Daily news auto-import + cleanup of old articles (settings: "NewsSync" in appsettings.json)
builder.Services.AddHostedService<FinalProject.Services.DailyNewsService>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (true)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
app.UseAuthorization();

app.MapControllers();

app.Run();
