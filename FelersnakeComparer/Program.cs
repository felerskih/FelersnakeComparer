using CliWrap;
using CliWrap.Buffered;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

const string BattlesnakePath = @"C:\Users\hensk\source\repos\FelersnakeComparer\BattleSnakeCli\battlesnake.exe";
const int TotalGames = 10;

var winCounts = new ConcurrentDictionary<string, int>();

var tasks = Enumerable.Range(0, TotalGames).Select(async gameIndex =>
{
    var result = await Cli.Wrap(BattlesnakePath)
        .WithWorkingDirectory(@"C:\Users\hensk\source\repos\FelersnakeComparer\BattleSnakeCli")
        .WithArguments(args => args
            .Add("play")
            .Add("-W").Add("11")
            .Add("-H").Add("11")
            .Add("--name").Add("local1")
            .Add("--url").Add("http://localhost:5000")
            .Add("--name").Add("local2")
            .Add("--url").Add("http://localhost:5000")
            .Add("--name").Add("prod1")
            .Add("--url").Add("https://felersnake.fly.dev")
            .Add("--name").Add("prod2")
            .Add("--url").Add("https://felersnake.fly.dev")
            .Add("--browser") // if you want to watch games
            .Add("--delay").Add("100"))
        .ExecuteBufferedAsync();

    var winner = ParseWinner(result.StandardError);

    if (winner != null)
    {
        winCounts.AddOrUpdate(winner, 1, (_, count) => count + 1);
        Console.WriteLine($"Game {gameIndex + 1}: Winner = {winner}");
    }
    else
    {
        Console.WriteLine($"Game {gameIndex + 1}: Could not determine winner");
    }
});

await Task.WhenAll(tasks);

Console.WriteLine("\n=== Results ===");
foreach (var (snake, wins) in winCounts.OrderByDescending(kv => kv.Value))
{
    Console.WriteLine($"{snake}: {wins}/{TotalGames} wins");
}

static string? ParseWinner(string output)
{
    // Adjust this regex to match the actual output format of battlesnake.cli
    var match = Regex.Match(output, @"(?i)(\S+?)\s+was the winner");
    return match.Success ? match.Groups[1].Value.Trim() : null;
}