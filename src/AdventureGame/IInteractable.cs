namespace AdventureGame;

public interface IInteractable
{
	string Name { get; }
	string Status { get; }
	bool TryInteract(out string message);
}
