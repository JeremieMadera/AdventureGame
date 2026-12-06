using Xunit;

namespace AdventureGame.Tests;

public class InteractableTests
{
	private sealed class TestMechanism : IInteractable
	{
		public string Name => "Test Mechanism";
		public string Status => Used ? "used" : "unused";
		public bool Used { get; private set; }

		public bool TryInteract(out string message)
		{
			Used = true;
			message = "Mechanism used.";
			return true;
		}
	}

	[Fact]
	public void Room_RegistersDifferentInteractiveTypesAndDispatchesByCapability()
	{
		Room room = new Room("Storage", "A lit room.");
		Room destination = new Room("Workshop", "A lit workshop.");
		Lever lever = new Lever("Lever", room, destination, Room.NORTH);
		TestMechanism mechanism = new TestMechanism();
		room.PlaceInteractable(lever);
		room.PlaceInteractable(mechanism);

		Assert.Equal(2, room.Interactables.Count);
		Assert.Same(lever, room.FindInteractable("LEVER"));
		Assert.Same(mechanism, room.FindInteractable("test mechanism"));
		Assert.Null(destination.FindInteractable("Lever"));
		IInteractable selected = Assert.IsAssignableFrom<IInteractable>(room.FindInteractable("Lever"));
		Assert.True(selected.TryInteract(out _));
		Assert.Equal("activated", selected.Status);
		Assert.Same(destination, room.GetNeighbor(Room.NORTH));
		Assert.False(selected.TryInteract(out _));
		Assert.True(room.FindInteractable("Test Mechanism")!.TryInteract(out _));
		Assert.True(mechanism.Used);
	}
}
