using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using DotLab.API.Controllers;
using DotLab.API.Mappers;
using DotLab.API.Models.Projects;
using DotLab.Database;
using DotLab.Database.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace DotLab.API.Tests.Controllers;

[TestClass]
public class ProjectControllerTests
{
    private static IMapper CreateMapper()
    {
        var expr = new MapperConfigurationExpression();
        // License key is optional for tests; using default configuration
        expr.AddProfile<ProjectProfile>();
        var loggerFactory = LoggerFactory.Create(_ => { });
        var cfg = new MapperConfiguration(expr, loggerFactory);
        return cfg.CreateMapper();
    }

    private static AppDbContext CreateContext(out SqliteConnection connection)
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var ctx = new AppDbContext(options);
        ctx.Database.EnsureCreated();
        return ctx;
    }

    private static Project CreateSampleProject()
    {
        return new Project
        {
            Name = "DotLab",
            JiraProjectId = 123,
            JiraComponentName = "DL-Component",
            GitlabRepositoryId = 456,
            GitProjectUrl = "https://gitlab.com/dotlab/dotlab",
            NotificationsChannelId = "channel-1",
            Workflow = new ProjectWorkflow
            {
                ReadyToReleaseStatusName = "Ready",
                ReadyToReleaseTransitionId = "RDY",
                FinalStatusName = "Done",
                FinalTransitionId = "DONE"
            }
        };
    }

    [TestMethod]
    public async Task GetById_NotFound_ReturnsNotFound()
    {
        await using var ctx = CreateContext(out var conn);
        await using var _ = conn; // dispose with ctx
        var mapper = CreateMapper();
        var controller = new ProjectController(ctx, mapper);

        var result = await controller.GetById(999, CancellationToken.None);

        Assert.IsInstanceOfType<NotFoundResult>(result.Result);
    }

    [TestMethod]
    public async Task GetById_ExistingProject_ReturnsDtoWithWorkflow()
    {
        await using var ctx = CreateContext(out var conn);
        await using var _ = conn;
        var mapper = CreateMapper();

        var proj = CreateSampleProject();
        ctx.Projects.Add(proj);
        await ctx.SaveChangesAsync(TestContext.CancellationTokenSource.Token);

        var controller = new ProjectController(ctx, mapper);
        var result = await controller.GetById(proj.Id, CancellationToken.None);

        Assert.IsNull(result.Result, "Expected ActionResult to contain value, not a result");
        var dto = result.Value!;
        Assert.AreEqual(proj.Id, dto.Id);
        Assert.AreEqual("DotLab", dto.Name);
        Assert.IsNotNull(dto.Workflow);
        Assert.AreEqual("Ready", dto.Workflow.ReadyToReleaseStatusName);
        Assert.AreEqual("DONE", dto.Workflow.FinalTransitionId);
    }

    [TestMethod]
    public async Task CreateProject_InvalidModel_ReturnsValidationProblem()
    {
        await using var ctx = CreateContext(out var conn);
        await using var _ = conn;
        var mapper = CreateMapper();
        var controller = new ProjectController(ctx, mapper);
        controller.ModelState.AddModelError("name", "required");

        var dto = new ProjectCreateDto
        {
            Name = "X",
            JiraProjectId = 1,
            JiraComponentName = "C",
            GitlabRepositoryId = 2,
            NotificationsChannelId = "N",
            Workflow = new ProjectWorkflowCreateDto
            {
                ReadyToReleaseStatusName = "R",
                ReadyToReleaseTransitionId = "R",
                FinalStatusName = "F",
                FinalTransitionId = "F"
            },
            GitProjectUrl = "https://gitlab.com/test/testproject"
        };

        var result = await controller.CreateProject(dto, CancellationToken.None);

        Assert.IsInstanceOfType<ObjectResult>(result.Result);
        var objResult = (ObjectResult)result.Result!;
        Assert.IsNotNull(objResult.Value);
        Assert.IsTrue(objResult.Value is ProblemDetails or ValidationProblemDetails);
    }

    [TestMethod]
    public async Task CreateProject_Success_ReturnsCreatedAndPersists()
    {
        await using var ctx = CreateContext(out var conn);
        await using var _ = conn;
        var mapper = CreateMapper();
        var controller = new ProjectController(ctx, mapper);

        var dto = new ProjectCreateDto
        {
            Name = "NewProject",
            JiraProjectId = 42,
            JiraComponentName = "Component",
            GitlabRepositoryId = 77,
            NotificationsChannelId = "chan",
            Workflow = new ProjectWorkflowCreateDto
            {
                ReadyToReleaseStatusName = "Ready",
                ReadyToReleaseTransitionId = "RDY",
                FinalStatusName = "Done",
                FinalTransitionId = "DONE"
            },
            GitProjectUrl = "https://gitlab.com/test/testproject"
        };

        var action = await controller.CreateProject(dto, CancellationToken.None);

        Assert.IsInstanceOfType<CreatedAtRouteResult>(action.Result);
        var created = (CreatedAtRouteResult)action.Result!;
        Assert.AreEqual("GetProjectById", created.RouteName);
        Assert.IsNotNull(created.RouteValues);

        // Verify response body
        var body = created.Value as ProjectResponseDto;
        Assert.IsNotNull(body);
        Assert.AreEqual("NewProject", body!.Name);
        Assert.IsNotNull(body.Workflow);

        // Verify persisted
        var id = (int)created.RouteValues!["id"]!;
        var fromDb = await ctx.Projects.Include(p => p.Workflow).SingleAsync(p => p.Id == id);
        Assert.AreEqual("NewProject", fromDb.Name);
        Assert.AreEqual("RDY", fromDb.Workflow.ReadyToReleaseTransitionId);
    }


    [TestMethod]
    public async Task CreateProject_DbUniqueViolation_ReturnsConflict409()
    {
        // Use fake context that throws DbUpdateException with UNIQUE inner message
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("conflict-db")
            .AddInterceptors(new ThrowOnSaveChangesInterceptor())
            .Options;
        await using var ctx = new AppDbContext(options);
        var mapper = CreateMapper();
        var controller = new ProjectController(ctx, mapper);

        var dto = new ProjectCreateDto
        {
            Name = "Any",
            JiraProjectId = 1,
            JiraComponentName = "C",
            GitlabRepositoryId = 2,
            NotificationsChannelId = "N",
            Workflow = new ProjectWorkflowCreateDto
            {
                ReadyToReleaseStatusName = "R",
                ReadyToReleaseTransitionId = "RID",
                FinalStatusName = "F",
                FinalTransitionId = "FID"
            },
            GitProjectUrl = "https://gitlab.com/test/testproject"       
        };

        var action = await controller.CreateProject(dto, CancellationToken.None);

        Assert.IsInstanceOfType<ConflictObjectResult>(action.Result);
        var conflict = (ConflictObjectResult)action.Result!;
        Assert.AreEqual(409, conflict.StatusCode);
        Assert.IsNotNull(conflict.Value);
    }

    private sealed class ThrowOnSaveChangesInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var inner = new Exception("UNIQUE constraint failed: dotlab.project_workflow.project_id");
            throw new DbUpdateException("Simulated unique violation", inner);
        }
    }

    public TestContext TestContext { get; set; }
}
