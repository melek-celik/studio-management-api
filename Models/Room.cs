namespace StudioManagement.Models;

public record Room(
    int Id,
    string Name,
    int Capacity = 10);
