namespace AdventureGame;

public interface ICommand
{
	public const string LOOK = "LOOK";
	public const string GO = "GO";
	public const string TAKE = "TAKE";
	public const string DROP = "DROP";
	public const string INVENTORY = "INVENTORY";
	public const string USE = "USE";
	public const string OPEN = "OPEN";
	public const string INTERACT = "INTERACT";
	public const string MAP = "MAP";

	string Verb { get; }
	bool HasValidArguments(string[] words, out string message);
	void Execute(Player player, string target);
	string DescribeInterruptedAttempt();
}
