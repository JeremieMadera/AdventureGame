using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AdventureGame;

public class MapCommand : ICommand
{
	public string Verb => ICommand.MAP;

	public bool HasValidArguments(string[] words, out string message)
	{
		if (words.Length == 1)
		{
			message = string.Empty;
			return true;
		}

		message = $"{Verb} takes no arguments.";
		return false;
	}

	public void Execute(Player player, string target)
	{
		ArgumentNullException.ThrowIfNull(player);
		Console.WriteLine(RenderMap(player));
	}

	public string DescribeInterruptedAttempt()
	{
		return "You fumble for your map in the darkness, drawing unwanted attention.";
	}

	public static string RenderMap(Player player)
	{
		Dictionary<Room, (int X, int Y)> positions = DiscoverLayout(player.CurrentRoom);

		int minX = positions.Values.Min(pos => pos.X);
		int maxX = positions.Values.Max(pos => pos.X);
		int minY = positions.Values.Min(pos => pos.Y);
		int maxY = positions.Values.Max(pos => pos.Y);

		Dictionary<(int X, int Y), Room> grid = new Dictionary<(int X, int Y), Room>();
		foreach (KeyValuePair<Room, (int X, int Y)> entry in positions)
		{
			grid.TryAdd(entry.Value, entry.Key);
		}

		Dictionary<Room, string> labels = new Dictionary<Room, string>();
		int cellWidth = 12;
		foreach (Room room in positions.Keys)
		{
			string label = FormatRoomLabel(room, player);
			labels[room] = label;
			if (label.Length > cellWidth)
			{
				cellWidth = label.Length;
			}
		}

		StringBuilder sb = new StringBuilder();
		sb.AppendLine("Dungeon Map:");

		for (int y = minY; y <= maxY; y++)
		{
			StringBuilder rowLine = new StringBuilder();
			for (int x = minX; x <= maxX; x++)
			{
				if (grid.TryGetValue((x, y), out Room? room))
				{
					rowLine.Append(Center(labels[room], cellWidth));
				}
				else
				{
					rowLine.Append(new string(' ', cellWidth));
				}

				if (x < maxX)
				{
					if (room is not null &&
						grid.TryGetValue((x + 1, y), out Room? eastRoom) &&
						ReferenceEquals(room.East, eastRoom))
					{
						Door? eastDoor = room.GetDoor(Room.EAST);
						rowLine.Append(eastDoor is not null && !eastDoor.IsOpen ? " =X= " : " --- ");
					}
					else
					{
						rowLine.Append("     ");
					}
				}
			}

			sb.AppendLine(rowLine.ToString().TrimEnd());

			if (y < maxY)
			{
				StringBuilder connectorLine = new StringBuilder();
				for (int x = minX; x <= maxX; x++)
				{
					if (grid.TryGetValue((x, y), out Room? room) &&
						grid.TryGetValue((x, y + 1), out Room? southRoom) &&
						ReferenceEquals(room.South, southRoom))
					{
						Door? southDoor = room.GetDoor(Room.SOUTH);
						string symbol = southDoor is not null && !southDoor.IsOpen ? "X" : "|";
						connectorLine.Append(Center(symbol, cellWidth));
					}
					else
					{
						connectorLine.Append(new string(' ', cellWidth));
					}

					if (x < maxX)
					{
						connectorLine.Append("     ");
					}
				}

				string connector = connectorLine.ToString().TrimEnd();
				if (connector.Length > 0)
				{
					sb.AppendLine(connector);
				}
			}
		}

		sb.Append("Legend: [Room*] = You are here, --- / | = Open passage, =X= / X = Closed/locked door");
		return sb.ToString();
	}

	private static Dictionary<Room, (int X, int Y)> DiscoverLayout(Room start)
	{
		Dictionary<Room, (int X, int Y)> positions = new Dictionary<Room, (int X, int Y)>(ReferenceEqualityComparer.Instance)
		{
			[start] = (0, 0)
		};

		Queue<Room> queue = new Queue<Room>();
		queue.Enqueue(start);

		(string Direction, int Dx, int Dy)[] steps =
		{
			(Room.NORTH, 0, -1),
			(Room.SOUTH, 0, 1),
			(Room.EAST, 1, 0),
			(Room.WEST, -1, 0)
		};

		while (queue.Count > 0)
		{
			Room current = queue.Dequeue();
			(int x, int y) = positions[current];

			foreach (var (direction, dx, dy) in steps)
			{
				Room? neighbor = current.GetNeighbor(direction);
				if (neighbor is not null && !positions.ContainsKey(neighbor))
				{
					positions[neighbor] = (x + dx, y + dy);
					queue.Enqueue(neighbor);
				}
			}
		}

		return positions;
	}

	private static string FormatRoomLabel(Room room, Player player)
	{
		bool isHere = ReferenceEquals(room, player.CurrentRoom);
		bool isRoomVisible = isHere
			? Program.HasLight(player)
			: room.IsLit || room.Items.OfType<Lamp>().Any(lamp => lamp.IsOn);

		string name = isRoomVisible ? room.Name : $"{room.Name} (Dark)";
		return isHere ? $"[{name}*]" : $"[{name}]";
	}

	private static string Center(string text, int width)
	{
		if (text.Length >= width)
		{
			return text;
		}

		int leftPadding = (width - text.Length) / 2;
		int rightPadding = width - text.Length - leftPadding;
		return new string(' ', leftPadding) + text + new string(' ', rightPadding);
	}
}
