namespace FocusPocuss.Web.AcceptanceTests.StepDefinitions;

[Binding]
[Scope(Feature = "Task continuation")]
public sealed class TaskContinuationStepDefinitions
{
    private readonly string _email = $"continuation-{Guid.NewGuid():N}@example.com";
    private readonly List<IBrowserContext> _contexts = [];
    private TaskContinuationPage _page = null!;

    [AfterScenario]
    public async Task AfterScenario()
    {
        foreach (var context in _contexts) await context.DisposeAsync();
    }

    [Given("a user is working on the first step of a task")]
    public async Task GivenAUserIsWorkingOnTheFirstStep()
    {
        await OpenBrowserAsync();
        await _page.RegisterAndLogInAsync(_email);
        await _page.StartFirstStepAsync(await _page.AddTaskAsync("Fix the task list"));
    }

    [When("the user finishes the step and leaves the next one for later")]
    public Task WhenTheUserFinishesTheStep() => _page.FinishStepAndLeaveNextAsync();

    [Then("the next step is offered first")]
    public Task ThenTheNextStepIsOffered() => _page.AssertNextStepOfferedAsync();

    [When("the user signs in again in a new browser")]
    public async Task WhenTheUserSignsInAgain()
    {
        await OpenBrowserAsync();
        await _page.LogInAsync(_email);
    }

    [When("another task is added")]
    public Task WhenAnotherTaskIsAdded() => _page.AddTaskAsync("Something added later");

    [When("the user starts the offered step")]
    public Task WhenTheUserStartsTheOfferedStep() => _page.StartOfferedStepAsync();

    [Then("the session shows the next step and the history keeps the first one")]
    public Task ThenTheHistoryKeepsTheFirstStep() => _page.AssertHistoryAsync();

    [When("the user leaves the session to continue later")]
    public Task WhenTheUserLeavesTheSession() => _page.LeaveSessionAsync();

    [Then("the unfinished step is ready to start again")]
    public Task ThenTheUnfinishedStepIsReady() => _page.AssertUnfinishedStepReadyAsync();

    [When("a different user signs in in the same browser")]
    public Task WhenADifferentUserSignsIn() => _page.SwitchUserAsync($"other-{Guid.NewGuid():N}@example.com");

    [Then("no earlier work is shown")]
    public Task ThenNoEarlierWorkIsShown() => _page.AssertNoEarlierWorkAsync();

    [When("the user finishes the step and saves the next one in a second tab")]
    public Task WhenTheNextStepIsSavedInASecondTab() => _page.FinishStepAndSaveNextInSecondTabAsync();

    [Then("the first tab keeps its text and shows the step that was saved")]
    public Task ThenTheFirstTabShowsTheSavedStep() => _page.AssertOldTabDoesNotOverwriteAsync();

    private async Task OpenBrowserAsync()
    {
        var context = await PlaywrightSetup.NewContextAsync(new() { Locale = "en-US" });
        _contexts.Add(context);
        _page = new TaskContinuationPage(await context.NewPageAsync());
    }
}
