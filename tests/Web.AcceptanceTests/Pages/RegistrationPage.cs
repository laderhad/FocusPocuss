namespace FocusPocuss.Web.AcceptanceTests.Pages;

public class RegistrationPage(IPage page) : BasePage(page)
{
    public override string PagePath => $"{BaseUrl}/register";

    public async Task RegisterAsync(string email, string password)
    {
        await Page.FillAsync("#email", email);
        await Page.FillAsync("#password", password);
        await Page.Locator("button[type='submit']").ClickAsync();
    }

    public Task AssertPasswordRequirementsAsync()
        => Assertions.Expect(Page.Locator("#password-helper"))
            .ToContainTextAsync("uppercase and lowercase letters, a number, and a special character");

    public async Task GotoLoggedOutAsync()
    {
        // Registration logs the user in, and the scenarios share one browser context.
        await Page.UnrouteAllAsync();
        await Page.Context.ClearCookiesAsync();
        await GotoAsync();
    }

    public Task FailLoginRequestsAsync()
        => Page.RouteAsync("**/api/Users/login?*", route => route.FulfillAsync(new() { Status = 503 }));

    public async Task AssertLoggedInOnTasksPageAsync()
    {
        await Assertions.Expect(Page).ToHaveURLAsync($"{BaseUrl}/tasks");
        await Assertions.Expect(Page.Locator("a:has-text('Log out')")).ToBeVisibleAsync();
    }

    public Task AssertLoginPageAsync()
        => Assertions.Expect(Page).ToHaveURLAsync($"{BaseUrl}/login");

    public Task AssertEmailInUseAsync()
        => Assertions.Expect(Page.Locator(".error"))
            .ToHaveTextAsync("An account with this email already exists.");
}
