namespace BuggyBoy;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var game = new BuggyBoyGame();
        game.Run();
    }
}
