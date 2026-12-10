using Docs.Data;
using Docs.Services;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(services => NpgsqlDataSource.Create(
    services.GetRequiredService<IConfiguration>().GetConnectionString("Docs")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Docs.")));
builder.Services.AddSingleton<DocumentChunkRepository>();
builder.Services.AddScoped<DocumentIndexingService>();
builder.Services.AddScoped<QuestionAnsweringService>();
builder.Services.AddHttpClient<OllamaEmbeddingClient>(ConfigureOllama);
builder.Services.AddHttpClient<AnswerModelClient>(ConfigureOllama);

var app = builder.Build();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

void ConfigureOllama(HttpClient client)
{
    var address = builder.Configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
    client.BaseAddress = new Uri(address.TrimEnd('/') + "/");
}
