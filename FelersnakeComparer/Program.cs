using CliWrap;
using CliWrap.Buffered;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using System.Xml.Linq;

const string BattlesnakePath = @"C:\Users\hensk\source\FelersnakeComparer\BattleSnakeCli";
const string BattlsnakeExe = BattlesnakePath + @"\battlesnake.exe";
const int TotalGames = 10;

List<string> SnakeNames = new List<string>()
{
    "local1", "local2", "prod1", "prod2"
};

ConcurrentDictionary<string, int> SnakeScores = new ConcurrentDictionary<string, int>();

foreach (var name in SnakeNames)
{
    SnakeScores.AddOrUpdate(name, 0, (_, count) => count);
}

var winCounts = new ConcurrentDictionary<string, int>();
var lastCounts = new ConcurrentDictionary<string, int>();

Console.WriteLine($"Starting {TotalGames} games...");
var tasks = Enumerable.Range(0, TotalGames).Select(async gameIndex =>
{
    var result = await Cli.Wrap(BattlsnakeExe)
        .WithWorkingDirectory(BattlesnakePath)
        .WithArguments(args => args
            .Add("play")
            .Add("-W").Add("11")
            .Add("-H").Add("11")
            .Add("--name").Add(SnakeNames[0])
            .Add("--url").Add("http://localhost:5000")
            .Add("--name").Add(SnakeNames[1])
            .Add("--url").Add("http://localhost:5000")
            .Add("--name").Add(SnakeNames[2])
            .Add("--url").Add("https://felersnake.fly.dev")
            .Add("--name").Add(SnakeNames[3])
            .Add("--url").Add("https://felersnake.fly.dev")
            //.Add("--browser") // if you want to watch games
            .Add("--delay").Add("100"))
        .ExecuteBufferedAsync();

    var winner = ParseWinner(result.StandardError);
    //regex parsing not working, so scores are broken
    var top2 = ParseTop2(result.StandardError);
    var top3 = ParseTop3(result.StandardError);

    foreach (var name in SnakeNames)
    {
        //All snakes stopping here every time, is top 3 or top 2 wrong?
        if (top3 != null && !top3.Contains(name))
        {
            SnakeScores.AddOrUpdate(name, 0, (_, count) => count - 1);
            lastCounts.AddOrUpdate(name, 1, (_, count) => count + 1);
        }
        if(top2 != null && !top2.Contains(name))
            SnakeScores.AddOrUpdate(name, 0, (_, count) => count - 1);
        if(top2 != null && top2.Contains(name))
            SnakeScores.AddOrUpdate(name, 0, (_, count) => count + 1);
    }

    if (winner != null)
    {
        winCounts.AddOrUpdate(winner, 1, (_, count) => count + 1);
        SnakeScores.AddOrUpdate(winner, 0, (_, count) => count + 1);
        Console.WriteLine($"Game {gameIndex + 1}: Winner = {winner}");
    }
    else
    {
        Console.WriteLine($"Game {gameIndex + 1}: Could not determine winner, likely a draw");
    }
});

await Task.WhenAll(tasks);

Console.WriteLine("\n=== Results ===");
foreach (var (snake, score) in SnakeScores.OrderByDescending(kv => kv.Value))
{
    Console.WriteLine($"{snake}: {winCounts.GetOrAdd(snake, 0)} wins :: {score} points :: {lastCounts.GetOrAdd(snake, 0)} losses");
}

static string? ParseWinner(string output)
{
    // Adjust this regex to match the actual output format of battlesnake.cli
    var match = Regex.Match(output, @"(?i)(\S+?)\s+was the winner");
    return match.Success ? match.Groups[1].Value.Trim() : null;
}

static string? ParseTop3(string output)
{
    var match = Regex.Match(output, @"(?i)\[\S+,\s\S+,\s\S+\]");
    if (match.Success)
    {
        var res = match.Groups[0].Value;
        res.Trim();
        res.Trim('[', ']');
        return res;
    }
    return null;
}

static string? ParseTop2(string output)
{
    var match = Regex.Match(output, @"(?i)\[\S+,\s\S+\]");
    if (match.Success)
    {
        var res = match.Groups[0].Value;
        res.Trim();
        return res;
    }
    return null;
}