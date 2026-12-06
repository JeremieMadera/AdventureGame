using System;

namespace AdventureGame;

public class Lever : IInteractable
{
	public string Name { get; }
	public Room Source { get; }
	public Room Destination { get; }
	public string Direction { get; }
	public bool IsActivated => ReferenceEquals(Source.GetNeighbor(Direction), Destination);
	public string Status => IsActivated ? "activated" : "inactive";

	public Lever(string name, Room source, Room destination, string direction)
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(destination);

		if (direction != Room.NORTH && direction != Room.SOUTH &&
			direction != Room.EAST && direction != Room.WEST)
		{
			throw new ArgumentException("Use a cardinal direction.", nameof(direction));
		}

		if (ReferenceEquals(source, destination))
		{
			throw new InvalidOperationException("A Lever cannot connect a room to itself.");
		}

		Name = name;
		Source = source;
		Destination = destination;
		Direction = direction;
	}

	public bool TryActivate(out string message)
	{
		if (IsActivated)
		{
			message = $"The {Name} has already opened the passage.";
			return false;
		}

		Source.Connect(Direction, Destination);
		message = $"You pull the {Name}. A new passage opens to the {Direction}.";
		return true;
	}

	public bool TryInteract(out string message)
	{
		return TryActivate(out message);
	}
}
