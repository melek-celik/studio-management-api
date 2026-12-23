using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

public record RoomDto(int Id, string Name, int Capacity);

public class RoomRequest
{
    [Required(ErrorMessage = "Salon adı zorunludur.")]
    public string Name { get; set; } = "";
    [Range(1, 500, ErrorMessage = "Kontenjan 1-500 arasında olmalıdır.")]
    public int Capacity { get; set; } = 10;
}

public class RegistrationRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Üye seçin.")]
    public int MemberId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Oturum seçin.")]
    public int SessionId { get; set; }
    // true: yalnızca oturum doluysa bekleme listesine alınır (Bekleme Listesi sayfası).
    public bool WaitlistOnly { get; set; }
}

public record RegistrationDto(int MemberId, string Member, int SessionId, DateOnly Date, string Time,
    string Lesson, string Room, string Status);

public record DueListItemDto(int MemberId, string Member, string Period, decimal Amount, bool IsPaid,
    bool IsRecorded, DateOnly? DueDate, DateOnly? PaidAt);

public record CollectionReportDto(string Type, DateOnly From, DateOnly To, decimal Collected, int PaidCount,
    decimal Pending, int PendingCount, string Currency);
