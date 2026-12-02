using ListovkiQuiz.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ListovkiQuiz.Pages;

/// <summary>
/// IN PLAIN WORDS: the code behind the registration page. It checks what the person typed
/// (rules for the name and the password), creates the account and logs the person in.
/// </summary>
public class RegisterModel : PageModel
{
    private readonly UserStore _store;

    public RegisterModel(UserStore store)
    {
        _store = store;
    }

    // What the person typed. "string?" because an empty box arrives as null.
    [BindProperty] public string? Username { get; set; }
    [BindProperty] public string? Password { get; set; }
    [BindProperty] public string? ConfirmPassword { get; set; }

    // A message shown above the form when something is wrong
    public string? Error { get; set; }

    public IActionResult OnGet()
    {
        // Already logged in? Nothing to do here.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        string username = (Username ?? "").Trim();
        string password = Password ?? "";

        // 1. Are the name and the password acceptable?
        string? problem = FindProblem(username, password);
        if (problem != null)
        {
            Error = problem;
            return Page();
        }

        // 2. Create the account (this fails if the name is already taken)
        var user = _store.CreateUser(username, password);
        if (user == null)
        {
            Error = "That username is already taken.";
            return Page();
        }

        // 3. The account is created - log the person in straight away
        await AuthHelper.SignInAsync(HttpContext, user, true);
        return RedirectToPage("/Index");
    }

    // Returns a message if something is wrong with the name or the password, or null if all is fine
    private string? FindProblem(string username, string password)
    {
        if (username.Length < 3 || username.Length > 20)
            return "The username must be 3 to 20 characters long.";

        foreach (char c in username)
        {
            if (!char.IsLetterOrDigit(c) && c != '_')
                return "The username can only contain letters, digits and _";
        }

        if (password.Length < 6 || password.Length > 100)
            return "The password must be 6 to 100 characters long.";

        if (password != ConfirmPassword)
            return "The two passwords are not the same.";

        return null;
    }
}
