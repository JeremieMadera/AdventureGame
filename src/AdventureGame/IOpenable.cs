namespace AdventureGame;

public interface IOpenable
{
	string Name { get; }
	bool TryOpen(Player player, out string message);
}
