using DotLab.API;
using DotLab.API.Mappers;
using DotLab.Database;
using DotLab.Gitlab;
using DotLab.Jira;
using DotLab.Jobs;
using DotLab.Jobs.Main._00._Init;
using DotLab.Mattermost;
using Hangfire;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddVaultBootstrapOptions()
    .AddGitLabOptions()
    .AddJiraOptions()
    .AddMattermostOptions();

var mappers = new List<Type> {
    typeof(ProjectProfile),
    typeof(VersionProfile),
    typeof(ReleaseProfile)
};
builder.Services.AddAutoMapper(cfg =>
{
    cfg.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"];
}, mappers);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services
    .ConfigureVault(builder)
    .ConfigureHangfire(builder)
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
    app.MapHangfireDashboard("/hangfire");
}

RecurringJob.AddOrUpdate<FetchPlannedReleasesJob>(
    "fetch-planned-releases", 
    j => j.RunAsync(JobCancellationToken.Null),
    Cron.Minutely, 
    new RecurringJobOptions
    {
        TimeZone = TimeZoneInfo.Utc
    });

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();