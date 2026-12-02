// IN PLAIN WORDS: this is where the website starts. It does three things:
//   1. decides which parts the website is made of (pages, questions, people, login)
//   2. turns the parts on, in the right order
//   3. starts the website
using ListovkiQuiz.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// ----- 1. The parts of the website -----

builder.Services.AddRazorPages();                      // the pages (Index, Quiz, Login ...)
builder.Services.AddSingleton<QuestionRepository>();   // the questions, read from Data/questions.json
builder.Services.AddSingleton<UserStore>();            // the people and their results, saved in App_Data

// Login works with a cookie. Pages marked [Authorize] send visitors who are not logged in to /Login.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
    });

var app = builder.Build();

// ----- 2. Turn the parts on -----

app.UseStaticFiles();      // pictures and the stylesheet
app.UseRouting();
app.UseAuthentication();   // reads the login cookie: who is this?
app.UseAuthorization();    // checks [Authorize]: is this person allowed here?
app.MapRazorPages();       // the pages

// ----- 3. Start the website -----

app.Run();
