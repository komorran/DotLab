using DotLab.Gitlab;
using DotLab.Jira;
using DotLab.Mattermost;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddGitLabOptions(builder.Configuration)
    .AddJiraOptions()
    .AddMattermostOptions();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services
    .AddGitLabClients()
    .AddJiraClients()
    .AddMattermostClients();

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