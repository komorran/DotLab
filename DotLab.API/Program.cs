using DotLab.Gitlab;
using DotLab.Jira;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddGitLabOptions(builder.Configuration)
    .AddJiraOptions();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services
    .AddGitLabClients()
    .AddJiraClients();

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