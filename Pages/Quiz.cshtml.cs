using System.Security.Claims;
using ListovkiQuiz.Models;
using ListovkiQuiz.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ListovkiQuiz.Pages;

/// <summary>
/// IN PLAIN WORDS: the code behind the test page.
///   Opening the page      -> builds a new exam or short test.
///   Pressing "Finish"     -> checks every answer, counts the points and saves the result.
/// </summary>
[Authorize]   // only logged-in people can take a test
public class QuizModel : PageModel
{
    private readonly QuestionRepository _repo;
    private readonly UserStore _store;

    public QuizModel(QuestionRepository repo, UserStore store)
    {
        _repo = repo;
        _store = store;
    }

    // The numbers of the questions in this test. The page sends them back (as hidden fields)
    // when the form is submitted, so we know which questions to check.
    [BindProperty]
    public List<int> Ids { get; set; } = new List<int>();

    // A unique code for this test (see Attempt.ExamCode). Sent back with the form too.
    [BindProperty]
    public string? ExamCode { get; set; }

    public List<Question> Questions { get; set; } = new List<Question>();

    // true = short test (5 or 10 questions), false = the full exam
    public bool IsShortTest { get; set; }

    // Everything below is filled in only after the test is finished
    public bool Submitted { get; set; }
    public Dictionary<int, List<int>> Picked { get; } = new Dictionary<int, List<int>>();  // question number -> ticked answers
    public Dictionary<int, bool> IsRight { get; } = new Dictionary<int, bool>();           // question number -> answered correctly?
    public List<int> WrongNumbers { get; } = new List<int>();                              // positions of the wrong questions
    public int CorrectCount { get; set; }
    public int PointsEarned { get; set; }

    // The points that were possible in this test (97 for the full exam)
    public int TotalPoints => Questions.Sum(q => q.Points);

    // Only the full exam has a pass mark
    public bool Passed => !IsShortTest && PointsEarned >= ExamRules.PassPoints;

    public int ScorePercent => TotalPoints == 0 ? 0 : PointsEarned * 100 / TotalPoints;
    public int PassPercent => ExamRules.PassPoints * 100 / ExamRules.TotalPoints;

    // ----- Opening the page: /Quiz is the full exam, /Quiz?size=5 or /Quiz?size=10 is a short test -----

    public void OnGet(int size = 0)
    {
        IsShortTest = ExamRules.ShortTestSizes.Contains(size);

        if (IsShortTest)
            Questions = _repo.BuildShortTest(size);
        else
            Questions = _repo.BuildExam();

        ExamCode = Guid.NewGuid().ToString();
    }

    // ----- Pressing the "Finish" button -----

    public IActionResult OnPost()
    {
        // 1. Find the questions of this test again
        var ids = Ids.Distinct().ToList();
        Questions = _repo.GetByIds(ids);

        // 2. Is it really a complete exam or short test? If the form was changed, start again.
        if (Questions.Count != ids.Count || !IsCompleteTest())
            return RedirectToPage();

        // 3. Check the answers, count the points and save the result
        Submitted = true;
        CheckAnswers();
        SaveAttempt();
        return Page();
    }

    // A complete test is either a full exam (45 questions, 97 points) or a short test (5 or 10 questions).
    // This also remembers which of the two it is.
    private bool IsCompleteTest()
    {
        bool isFullExam = Questions.Count == ExamRules.QuestionCount && TotalPoints == ExamRules.TotalPoints;
        IsShortTest = ExamRules.ShortTestSizes.Contains(Questions.Count);
        return isFullExam || IsShortTest;
    }

    // Goes through the questions one by one: was it answered correctly? Adds up the points.
    private void CheckAnswers()
    {
        for (int i = 0; i < Questions.Count; i++)
        {
            Question question = Questions[i];

            List<int> picked = ReadTickedAnswers(question);
            bool right = question.IsAnsweredCorrectly(picked);

            Picked[question.Id] = picked;
            IsRight[question.Id] = right;

            if (right)
            {
                CorrectCount++;
                PointsEarned += question.Points;
            }
            else
            {
                WrongNumbers.Add(i + 1);
            }
        }
    }

    // The ticked answers of a question arrive in the form under the name q<question number>
    private List<int> ReadTickedAnswers(Question question)
    {
        var picked = new List<int>();

        foreach (var value in Request.Form["q" + question.Id])
        {
            if (int.TryParse(value, out int answerNumber))
                picked.Add(answerNumber);
        }

        return picked;
    }

    // Remembers this result in the history of the logged-in person
    private void SaveAttempt()
    {
        // The login cookie holds the number of the person
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId);

        _store.AddAttempt(new Attempt
        {
            UserId = userId,
            TakenAt = DateTime.UtcNow,
            Points = PointsEarned,
            CorrectCount = CorrectCount,
            Passed = Passed,
            IsShortTest = IsShortTest,
            QuestionCount = Questions.Count,
            TotalPoints = TotalPoints,
            ExamCode = ExamCode ?? ""
        });
    }
}
