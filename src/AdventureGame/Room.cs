namespace AdventureGame;

public class Room
{
	public const string NORTH = "NORTH";
	public const string SOUTH = "SOUTH";
	public const string EAST = "EAST";
	public const string WEST = "WEST";

	public string Name { get; }
	public string Description { get; set; }
	public bool IsLit { get; }

	private readonly List<Item> _items = new List<Item>();
	private readonly Dictionary<string, Door> _doors = new Dictionary<string, Door>();
	private readonly List<IInteractable> _interactables = new List<IInteractable>();
	private readonly List<Goblin> _goblins = new List<Goblin>();

	public IReadOnlyList<Item> Items => _items.AsReadOnly();
	public IReadOnlyList<IInteractable> Interactables => _interactables.AsReadOnly();
	public IReadOnlyList<Goblin> Goblins => _goblins.AsReadOnly();
	public TreasureChest? Chest { get; private set; }

	public Room? North { get; private set; }
	public Room? South { get; private set; }
	public Room? East { get; private set; }
	public Room? West { get; private set; }

	public Room(string name, string description) : this(name, description, true)
	{
	}

	public Room(string name, string description, bool isLit)
	{
		Name = name;
		Description = description;
		IsLit = isLit;
	}

	public Room? GetNeighbor(string direction)
	{
		return direction switch
		{
			NORTH => North,
			SOUTH => South,
			EAST => East,
			WEST => West,
			_ => null
		};
	}

	public static string GetReciprocalDirection(string direction)
	{
		return direction switch
		{
			NORTH => SOUTH,
			SOUTH => NORTH,
			EAST => WEST,
			WEST => EAST,
			_ => throw new ArgumentException($"Use {NORTH}, {SOUTH}, {EAST}, or {WEST}.", nameof(direction))
		};
	}

	public void Connect(string direction, Room room)
	{
		ArgumentNullException.ThrowIfNull(room, nameof(room));

		if (ReferenceEquals(this, room))
		{
			throw new InvalidOperationException("A room cannot be its own neighbor.");
		}

		string reciprocalDirection = GetReciprocalDirection(direction);

		Room? thereFromHere = this.GetNeighbor(direction);
		Room? hereFromThere = room.GetNeighbor(reciprocalDirection);

		if (thereFromHere is not null || hereFromThere is not null)
		{
			throw new InvalidOperationException("One or both rooms have a preexisting connection.");
		}

		this.SetNeighbor(direction, room);
		room.SetNeighbor(reciprocalDirection, this);
	}

	public void PlaceItem(Item item)
	{
		ArgumentNullException.ThrowIfNull(item);

		if (_items.Exists(current => ReferenceEquals(current, item)))
		{
			throw new InvalidOperationException("This room already contains the item.");
		}

		_items.Add(item);
	}

	public void RemoveItem(Item item)
	{
		ArgumentNullException.ThrowIfNull(item);

		int itemIndex = _items.FindIndex(current => ReferenceEquals(current, item));

		if (itemIndex < 0)
		{
			throw new InvalidOperationException("This room does not contain the item.");
		}

		_items.RemoveAt(itemIndex);
	}

	public Item? FindItem(string itemName)
	{
		return _items.Find(item => string.Equals(item.Name, itemName, StringComparison.OrdinalIgnoreCase));
	}

	public Door? GetDoor(string direction)
	{
		return _doors.TryGetValue(direction, out Door? door) ? door : null;
	}

	public Door? FindDoor(string doorName)
	{
		foreach (Door door in _doors.Values)
		{
			if (string.Equals(door.Name, doorName, StringComparison.OrdinalIgnoreCase))
			{
				return door;
			}
		}

		return null;
	}

	public void AttachDoor(string direction, Door door)
	{
		ArgumentNullException.ThrowIfNull(door);

		string opposite = direction switch
		{
			NORTH => SOUTH,
			SOUTH => NORTH,
			EAST => WEST,
			WEST => EAST,
			_ => throw new ArgumentException("Use a cardinal direction.", nameof(direction))
		};

		Room? neighbor = GetNeighbor(direction);

		if (neighbor is null || !ReferenceEquals(neighbor.GetNeighbor(opposite), this))
		{
			throw new InvalidOperationException("Attach a door to an existing reciprocal passage.");
		}

		if (GetDoor(direction) is not null || neighbor.GetDoor(opposite) is not null)
		{
			throw new InvalidOperationException("This passage already has a door.");
		}

		_doors.Add(direction, door);
		neighbor._doors.Add(opposite, door);
	}

	public void PlaceInteractable(IInteractable interactable)
	{
		ArgumentNullException.ThrowIfNull(interactable);

		if (string.IsNullOrWhiteSpace(interactable.Name))
		{
			throw new ArgumentException("An interactive object must have a name.", nameof(interactable));
		}

		if (FindInteractable(interactable.Name) is not null)
		{
			throw new InvalidOperationException("This room already contains an interactive object with that name.");
		}

		_interactables.Add(interactable);
	}

	public IInteractable? FindInteractable(string name)
	{
		foreach (IInteractable interactable in _interactables)
		{
			if (string.Equals(interactable.Name, name, StringComparison.OrdinalIgnoreCase))
			{
				return interactable;
			}
		}

		return null;
	}

	public void PlaceChest(TreasureChest chest)
	{
		ArgumentNullException.ThrowIfNull(chest);

		if (Chest is not null)
		{
			throw new InvalidOperationException("This room already contains a Chest.");
		}

		Chest = chest;
	}

	public IOpenable? FindOpenable(string name)
	{
		Door? door = FindDoor(name);

		if (door is not null)
		{
			return door;
		}

		if (Chest is not null && string.Equals(Chest.Name, name, StringComparison.OrdinalIgnoreCase))
		{
			return Chest;
		}

		return null;
	}

	public void PlaceGoblin(Goblin goblin)
	{
		ArgumentNullException.ThrowIfNull(goblin);

		if (string.IsNullOrWhiteSpace(goblin.Name))
		{
			throw new ArgumentException("A Goblin must have a name.", nameof(goblin));
		}

		if (FindGoblin(goblin.Name) is not null)
		{
			throw new InvalidOperationException("A Goblin with that name already exists in this room.");
		}

		if (GetNeighbor(goblin.GuardedDirection) is null)
		{
			throw new InvalidOperationException("A Goblin must guard an existing exit.");
		}

		foreach (Goblin existing in _goblins)
		{
			if (ReferenceEquals(existing, goblin) || existing.GuardedDirection == goblin.GuardedDirection)
			{
				throw new InvalidOperationException("This exit already has a Goblin guard.");
			}
		}

		_goblins.Add(goblin);
	}

	public Goblin? FindGoblin(string name)
	{
		foreach (Goblin goblin in _goblins)
		{
			if (string.Equals(goblin.Name, name, StringComparison.OrdinalIgnoreCase))
			{
				return goblin;
			}
		}

		return null;
	}

	public Goblin? FindGuard(string direction)
	{
		foreach (Goblin goblin in _goblins)
		{
			if (goblin.GuardedDirection == direction)
			{
				return goblin;
			}
		}

		return null;
	}

	public bool RemoveGoblin(Goblin goblin)
	{
		return _goblins.Remove(goblin);
	}

	private void SetNeighbor(string direction, Room neighbor)
	{
		switch (direction)
		{
			case NORTH: North = neighbor; break;
			case SOUTH: South = neighbor; break;
			case EAST: East = neighbor; break;
			case WEST: West = neighbor; break;
			default: throw new ArgumentException($"Use {NORTH}, {SOUTH}, {EAST}, or {WEST}.", nameof(direction));
		}
	}
}
