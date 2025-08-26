using DotLab.Gitlab;
using DotLab.Gitlab.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services
    .AddOptions<GitLabOptions>()
    .Bind(builder.Configuration.GetSection("GitLab"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.BaseUrl), "GitLab:BaseUrl is required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.PersonalAccessToken), "GitLab:PersonalAccessToken is required")
    .ValidateOnStart();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services.ConfigureGitLabIntegrations();

var app = builder.Build();

// Configure the HTTP request pipeline.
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