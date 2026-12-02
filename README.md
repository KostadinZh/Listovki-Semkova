# Listovki Quiz

A practice website for the driving theory exam (category B). A visitor registers, logs in, takes the full exam
(45 questions, 97 points, 87 points to pass) or a short test (5 or 10 questions), and can always see all past results.

## How to run it
You need the free [.NET SDK](https://dotnet.microsoft.com/download) (version 10).

    dotnet run

Then open http://localhost:5000 in the browser. To run the unit tests: `cd ListovkiQuiz.Tests` and `dotnet test`.

## How it works, in plain words
1. **The questions** are in the text file `Data/questions.json`. The program reads them when it starts.
2. **A person registers.** Only a scrambled version of the password (a "hash") is saved, never the password itself.
3. **The person starts a test.** The program picks random questions. The full exam follows a fixed recipe
   (`Models/ExamRules.cs`), so it is always 45 questions worth exactly 97 points. Questions with a video are never used.
4. **The person presses "Finish".** The program checks every question. A question gives its points only if the
   person ticked exactly the correct answers - no more, no fewer.
5. **The result is saved**, so it appears under "My attempts" next time. Short tests are listed separately
   and do not change the exam statistics.

## Where the data is saved
There is no database to install. Everything is saved in simple text files:

| File | What is in it | Goes to GitHub? |
|------|---------------|-----------------|
| `Data/questions.json` | The 1,440 exam questions | Yes |
| `App_Data/users.json` | The registered people (name + scrambled password) | **No** |
| `App_Data/attempts.json` | The result of every finished test | **No** |

The two files in `App_Data/` are created automatically the first time somebody registers. The folder is listed in
`.gitignore`, so the accounts never leave the computer. If somebody deletes the folder, the website still works,
but the accounts and results are gone.

## What each file does
| File | Job |
|------|-----|
| `Program.cs` | Starts the website |
| `Data/questions.json` | The questions |
| `Models/Question.cs` | One question and its answers, plus the answer-checking rule |
| `Models/AppUser.cs`, `Models/Attempt.cs` | One registered person; the result of one test |
| `Models/ExamRules.cs` | The numbers 45 / 97 / 87 and the recipe of the exam |
| `Services/QuestionRepository.cs` | Reads the questions, builds exams and short tests |
| `Services/UserStore.cs` | Registers people, checks logins, saves and lists results |
| `Services/Passwords.cs` | Scrambles passwords and checks them |
| `Services/AuthHelper.cs` | Gives the browser the login cookie |
| `Pages/Index`, `Quiz`, `History`, `Login`, `Register`, `Logout` | The pages (each has a `.cshtml` for how it looks and a `.cshtml.cs` for what it does) |
| `Pages/Shared/_Layout.cshtml` | The header and footer shown on every page |
| `wwwroot/css/site.css` | All colours and styling |
| `ListovkiQuiz.Tests/` | The unit tests |

## Pictures
The question pictures are in `wwwroot/assets/` (for example `wwwroot/assets/30115.png`).
`tools/download-assets.ps1` can download them again.
