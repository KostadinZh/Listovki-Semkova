using System.Text.Json;
using ListovkiQuiz.Models;

namespace ListovkiQuiz.Services;

/// <summary>
/// IN PLAIN WORDS: keeps the registered people and the results of their tests.
/// Everything is saved in two text files inside the App_Data folder:
///   users.json    - the registered people
///   attempts.json - the results of all finished tests
/// Every action works the same way: open the file, read it, change it if needed, save it again.
/// </summary>
public class UserStore
{
    // Makes sure only one request at a time works with the files
    private readonly object _lock = new object();

    private readonly string _usersFile;
    private readonly string _attemptsFile;

    // Makes the saved files easy to read for a human (every value on its own line)
    private static readonly JsonSerializerOptions PrettyJson = new JsonSerializerOptions { WriteIndented = true };

    public UserStore(IWebHostEnvironment env)
    {
        string folder = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(folder);

        _usersFile = Path.Combine(folder, "users.json");
        _attemptsFile = Path.Combine(folder, "attempts.json");
    }

    /// <summary>Registers a new person. Returns null if the username is already taken.</summary>
    public AppUser? CreateUser(string username, string password)
    {
        // Scrambling the password takes a moment on purpose, so it is done before waiting for the lock
        string hash = Passwords.Hash(password);

        lock (_lock)
        {
            List<AppUser> users = LoadUsers();

            // Is there already a person with this name? ("Ivan" and "ivan" count as the same name)
            if (users.Any(u => SameName(u.Username, username)))
                return null;

            var user = new AppUser
            {
                Id = users.Count == 0 ? 1 : users.Max(u => u.Id) + 1,
                Username = username,
                PasswordHash = hash,                 // the password itself is never saved
                CreatedAt = DateTime.UtcNow
            };

            users.Add(user);
            SaveUsers(users);
            return user;
        }
    }

    /// <summary>Returns the person if the username and password are right, otherwise null.</summary>
    public AppUser? CheckLogin(string username, string password)
    {
        AppUser? user;
        lock (_lock)
        {
            user = LoadUsers().FirstOrDefault(u => SameName(u.Username, username));
        }

        if (user == null)
            return null;

        return Passwords.Verify(password, user.PasswordHash) ? user : null;
    }

    /// <summary>Saves the result of a finished test. The same test (same ExamCode) is never saved twice.</summary>
    public void AddAttempt(Attempt attempt)
    {
        lock (_lock)
        {
            List<Attempt> attempts = LoadAttempts();

            // Already saved? (for example the page was refreshed after finishing)
            if (attempt.ExamCode != "" && attempts.Any(a => a.ExamCode == attempt.ExamCode))
                return;

            attempt.Id = attempts.Count == 0 ? 1 : attempts.Max(a => a.Id) + 1;
            attempts.Add(attempt);
            SaveAttempts(attempts);
        }
    }

    /// <summary>All results of one person, newest first.</summary>
    public List<Attempt> GetAttempts(int userId)
    {
        lock (_lock)
        {
            return LoadAttempts()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.TakenAt)
                .ToList();
        }
    }

    // ----- Reading and writing the two files -----

    private List<AppUser> LoadUsers()
    {
        if (!File.Exists(_usersFile))
            return new List<AppUser>();

        string json = File.ReadAllText(_usersFile);
        return JsonSerializer.Deserialize<List<AppUser>>(json) ?? new List<AppUser>();
    }

    private void SaveUsers(List<AppUser> users)
    {
        File.WriteAllText(_usersFile, JsonSerializer.Serialize(users, PrettyJson));
    }

    private List<Attempt> LoadAttempts()
    {
        if (!File.Exists(_attemptsFile))
            return new List<Attempt>();

        string json = File.ReadAllText(_attemptsFile);
        return JsonSerializer.Deserialize<List<Attempt>>(json) ?? new List<Attempt>();
    }

    private void SaveAttempts(List<Attempt> attempts)
    {
        File.WriteAllText(_attemptsFile, JsonSerializer.Serialize(attempts, PrettyJson));
    }

    // "ivan", "Ivan" and "IVAN" are the same name. This also works for Bulgarian letters.
    private static bool SameName(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
}
