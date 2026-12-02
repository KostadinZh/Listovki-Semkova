using ListovkiQuiz.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ListovkiQuiz.Pages;

/// <summary>
/// IN PLAIN WORDS: the code behind the home page. It only tells the page how many questions the question bank has.
/// </summary>
public class IndexModel : PageModel
{
    private readonly QuestionRepository _repo;

    public IndexModel(QuestionRepository repo)
    {
        _repo = repo;
    }

    public int PoolSize => _repo.PoolSize;

    public void OnGet()
    {
    }
}
