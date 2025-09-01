using DotLab.API;
using DotLab.Database;
using DotLab.Gitlab;
using DotLab.Jira;
using DotLab.Mattermost;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddVaultBootstrapOptions()
    .AddGitLabOptions()
    .AddJiraOptions()
    .AddMattermostOptions();

builder.Services.AddAutoMapper(cfg =>
{
    cfg.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"];
}, typeof(ProjectProfile));

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services
    .ConfigureVault(builder)
    .AddGitLabClients()
    .AddJiraClients()
    .AddMattermostClients();

var connectionString = builder.Configuration.GetConnectionString("Postgres");
builder.Services.ConfigureDatabase(connectionString);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();