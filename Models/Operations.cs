namespace StudioManagement.Models;

public record Equipment(int Id, string Name, int RoomId, int Qty, string Status, DateOnly LastService, DateOnly NextService);

public record Announcement(int Id, string Title, string Text, string Tag, bool Pinned, DateOnly Date);
