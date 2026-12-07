using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

await DemoSite.Create(args).RunAsync();

public static class DemoSite
{
    // Fixed synthetic identities for this localhost exercise only.
    private const string MemberToken = "demo-member-token";
    private const string AdminToken = "demo-admin-token";
    private const string AuthScheme = CookieAuthenticationDefaults.AuthenticationScheme;

    public static WebApplication Create(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddAuthentication(AuthScheme).AddCookie(options =>
        {
            options.LoginPath = "/login";
            options.Cookie.Name = "regression-demo-session";
        });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        var tasks = new ConcurrentDictionary<Guid, TaskItem>();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/", () => Results.Redirect("/tasks"));
        app.MapGet("/login", () => Html("Sign in", """
            <h1>Sign in</h1>
            <form method="post" action="/login">
              <label for="username">Username</label>
              <input id="username" name="username" autocomplete="username" required>
              <label for="password">Password</label>
              <input id="password" name="password" type="password" autocomplete="current-password" required>
              <button type="submit">Sign in</button>
            </form>
            """));

        app.MapPost("/login", async (HttpContext context) =>
        {
            var form = await context.Request.ReadFormAsync();
            if (form["username"] != "member" || form["password"] != "demo-password")
                return Html("Sign in failed", "<h1>Sign in failed</h1>", 401);

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "member")], AuthScheme);
            await context.SignInAsync(AuthScheme, new ClaimsPrincipal(identity));
            return Results.Redirect("/tasks");
        });

        app.MapGet("/tasks", (string? created) =>
        {
            var items = string.Join("", tasks.Values.OrderBy(task => task.Title, StringComparer.Ordinal)
                .Select(task => $"<li>{HtmlEncoder.Default.Encode(task.Title)}</li>"));
            var status = created == "yes" ? "<p role=\"status\">Task saved</p>" : "";
            return Html("Task board", $"""
                <h1>Task board</h1>
                {status}
                <form method="post" action="/tasks">
                  <label for="title">Task title</label>
                  <input id="title" name="title" maxlength="100" required>
                  <button type="submit">Add task</button>
                </form>
                <ul aria-label="Tasks">{items}</ul>
                """);
        }).RequireAuthorization();

        app.MapPost("/tasks", async (HttpContext context) =>
        {
            var form = await context.Request.ReadFormAsync();
            var title = ValidTitle(form["title"].ToString());
            if (title is null)
                return Html("Invalid task", "<h1>Enter a task title from 1 to 100 characters</h1>", 400);

            AddTask(title);
            return Results.Redirect("/tasks?created=yes");
        }).RequireAuthorization();

        app.MapPost("/api/tasks", (HttpContext context, CreateTask request) =>
        {
            if (Authorize(context) is { } denial) return denial;
            if (ValidTitle(request.Title) is not { } title)
                return Results.BadRequest(new { error = "Title must contain 1 to 100 characters." });

            var task = AddTask(title);
            return Results.Created($"/api/tasks/{task.Id}", task);
        });

        app.MapGet("/api/tasks/{id:guid}", (HttpContext context, Guid id) =>
        {
            if (Authorize(context) is { } denial) return denial;
            return tasks.TryGetValue(id, out var task) ? Results.Ok(task) : Results.NotFound();
        });

        app.MapGet("/api/admin/summary", (HttpContext context) =>
            Authorize(context, adminOnly: true) ?? Results.Ok(new { taskCount = tasks.Count }));

        return app;

        TaskItem AddTask(string title)
        {
            var task = new TaskItem(Guid.NewGuid(), title, "open");
            tasks[task.Id] = task;
            return task;
        }
    }

    private static IResult? Authorize(HttpContext context, bool adminOnly = false)
    {
        var header = context.Request.Headers.Authorization.ToString();
        var isAdmin = header == $"Bearer {AdminToken}";
        if (!isAdmin && header != $"Bearer {MemberToken}")
        {
            context.Response.Headers.WWWAuthenticate = "Bearer realm=\"demo\"";
            return Results.Unauthorized();
        }

        return adminOnly && !isAdmin ? Results.StatusCode(403) : null;
    }

    private static string? ValidTitle(string? value)
    {
        var title = value?.Trim();
        return title is { Length: >= 1 and <= 100 } ? title : null;
    }

    private static IResult Html(string title, string content, int status = 200) =>
        Results.Content($"""
            <!doctype html>
            <html lang="en"><head><meta charset="utf-8"><title>{title}</title></head>
            <body><main>{content}</main></body></html>
            """, "text/html; charset=utf-8", statusCode: status);

    public sealed record CreateTask(string? Title);
    public sealed record TaskItem(Guid Id, string Title, string Status);
}
