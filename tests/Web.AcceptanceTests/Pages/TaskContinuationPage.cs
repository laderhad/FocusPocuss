using System.Text.RegularExpressions;
using Npgsql;

namespace FocusPocuss.Web.AcceptanceTests.Pages;

public class TaskContinuationPage(IPage page) : BasePage(page)
{
    public const string FirstStep = "Reproduce the wrong task opening once.";
    public const string NextStep = "Write a failing test for the open session.";
    private const string Note = "B was suggested while A was open.";
    private const string WorkUrl = "https://example.com/pull/1";
    private const string Password = "Testing1234!";

    public override string PagePath => $"{BaseUrl}/tasks";

    private ILocator Card => Page.Locator(".task-continuation");

    public async Task RegisterAndLogInAsync(string email)
    {
        var response = await Page.APIRequest.PostAsync($"{BaseUrl}/api/Users/register",
            new() { DataObject = new { email, password = Password } });
        response.Ok.ShouldBeTrue();
        await LogInAsync(email);
    }

    public async Task LogInAsync(string email)
    {
        var loginPage = new LoginPage(Page);
        await loginPage.GotoAsync();
        await loginPage.SetEmail(email);
        await loginPage.SetPassword(Password);
        await loginPage.ClickLogin();
        // A signed-in user lands on their work, not on the introduction.
        await Assertions.Expect(Page).ToHaveURLAsync(PagePath);
    }

    public async Task<int> AddTaskAsync(string originalInput)
    {
        var response = await Page.APIRequest.PostAsync($"{BaseUrl}/api/tasks",
            new() { DataObject = new { originalInput } });
        response.Ok.ShouldBeTrue();
        return (await response.JsonAsync())!.Value.GetProperty("id").GetInt32();
    }

    public async Task StartFirstStepAsync(int taskId)
    {
        await SaveStartPlanAsync(taskId);
        await Page.GotoAsync($"{PagePath}/{taskId}");
        await Page.Locator(".focus-start-button").ClickAsync();
        await AssertSessionAsync(FirstStep);
    }

    public async Task FinishStepAndLeaveNextAsync()
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "This step is done", Exact = true }).ClickAsync();
        await Page.GetByLabel("What comes next?").FillAsync(NextStep);
        await Page.GetByText("Add a note or link").ClickAsync();
        await Page.GetByLabel("Where I left off").FillAsync(Note);
        await Page.GetByLabel("Work link").FillAsync(WorkUrl);
        await CaptureScreenshotAsync("next-step");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Leave for later", Exact = true }).ClickAsync();
        await Assertions.Expect(Page).ToHaveURLAsync(PagePath);
    }

    public async Task AssertNextStepOfferedAsync()
    {
        await GotoAsync();
        await Assertions.Expect(Card.Locator("h2")).ToHaveTextAsync(NextStep);
        await Assertions.Expect(Card).ToContainTextAsync(Note);
        var link = Card.GetByRole(AriaRole.Link, new() { Name = "Open the work (example.com)" });
        await Assertions.Expect(link).ToHaveAttributeAsync("href", WorkUrl);
        await Assertions.Expect(link).ToHaveAttributeAsync("target", "_blank");
        await CaptureScreenshotAsync("continuation");
    }

    public async Task StartOfferedStepAsync()
    {
        await Card.Locator(".focus-start-button").ClickAsync();
        await AssertSessionAsync(NextStep);
    }

    public async Task AssertHistoryAsync()
    {
        await Page.GotoAsync($"{BaseUrl}/history");
        var items = Page.Locator(".session-history-item");
        await Assertions.Expect(items).ToHaveCountAsync(2);
        await Assertions.Expect(items.Nth(0)).ToContainTextAsync(NextStep);
        await Assertions.Expect(items.Nth(1)).ToContainTextAsync(FirstStep);
        await Assertions.Expect(items.Nth(1)).ToContainTextAsync("Completed");
    }

    public async Task LeaveSessionAsync()
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Continue later", Exact = true }).ClickAsync();
        await Assertions.Expect(Page.Locator("#focus-completed-title")).ToHaveTextAsync("The session ended here.");
    }

    public async Task AssertUnfinishedStepReadyAsync()
    {
        await Assertions.Expect(Page.Locator("#next-step-title")).ToHaveTextAsync(FirstStep);
        await Page.GetByRole(AriaRole.Link, new() { Name = "Back to tasks", Exact = true }).ClickAsync();
        await Assertions.Expect(Card.Locator("h2")).ToHaveTextAsync(FirstStep);
    }

    public async Task SwitchUserAsync(string email)
    {
        // Stay in the same page, so anything cached for the first user would still be there.
        await Page.APIRequest.PostAsync($"{BaseUrl}/api/Users/register",
            new() { DataObject = new { email, password = Password } });
        await Page.GetByRole(AriaRole.Link, new() { Name = "Log out", Exact = true }).ClickAsync();
        await Page.FillAsync("#email", email);
        await Page.FillAsync("#password", Password);
        await Page.Locator("button[type='submit']").ClickAsync();
        await Assertions.Expect(Page).ToHaveURLAsync(PagePath);
    }

    public async Task AssertNoEarlierWorkAsync()
    {
        await Assertions.Expect(Page.Locator(".task-history-state")).ToHaveTextAsync("No saved tasks yet.");
        await Assertions.Expect(Card).ToHaveCountAsync(0);
        await Assertions.Expect(Page.GetByText(FirstStep)).ToHaveCountAsync(0);
    }

    public async Task FinishStepAndSaveNextInSecondTabAsync()
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "This step is done", Exact = true }).ClickAsync();
        await Page.GetByLabel("What comes next?").FillAsync("Text from the old tab");

        var secondTab = await Page.Context.NewPageAsync();
        await secondTab.GotoAsync(Page.Url);
        await secondTab.GetByLabel("What comes next?").FillAsync(NextStep);
        await secondTab.GetByRole(AriaRole.Button, new() { Name = "Leave for later", Exact = true }).ClickAsync();
        await Assertions.Expect(secondTab.Locator(".task-continuation h2")).ToHaveTextAsync(NextStep);
        await secondTab.CloseAsync();
    }

    public async Task AssertOldTabDoesNotOverwriteAsync()
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = "Leave for later", Exact = true }).ClickAsync();
        await Assertions.Expect(Page.Locator("#next-step-error")).ToContainTextAsync("This task changed in another tab.");
        await Assertions.Expect(Page.Locator("#next-step-error")).ToContainTextAsync(NextStep);
        await Assertions.Expect(Page.GetByLabel("What comes next?")).ToHaveValueAsync("Text from the old tab");
        await GotoAsync();
        await Assertions.Expect(Card.Locator("h2")).ToHaveTextAsync(NextStep);
    }

    private async Task AssertSessionAsync(string action)
    {
        await Assertions.Expect(Page).ToHaveURLAsync(new Regex(@"/focus/\d+$"));
        await Assertions.Expect(Page.Locator("#focus-action")).ToHaveTextAsync(action);
    }

    // Stands in for the AI service only; every later request uses the real API and database.
    private static async Task SaveStartPlanAsync(int taskId)
    {
        await using var connection = new NpgsqlConnection(
            await AspireSetup.App.GetConnectionStringAsync(Services.Database));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "TaskStartPlans" ("TaskItemId", "Message", "NextAction", "SuggestedDurationMinutes",
                "Language", "Model", "PromptVersion", "Created", "LastModified")
            VALUES (@taskId, 'A small first step is enough.', @action, 8, 'en', 'test-model', 'test-prompt', now(), now())
            """, connection);
        command.Parameters.AddWithValue("taskId", taskId);
        command.Parameters.AddWithValue("action", FirstStep);
        await command.ExecuteNonQueryAsync();
    }

    private async Task CaptureScreenshotAsync(string name)
    {
        var artifacts = Environment.GetEnvironmentVariable("PLAYWRIGHT_ARTIFACTS_DIR");
        if (!string.IsNullOrWhiteSpace(artifacts))
            await Page.ScreenshotAsync(new() { Path = Path.Combine(artifacts, $"{name}.png"), FullPage = true });
    }
}
