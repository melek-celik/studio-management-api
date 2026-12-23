using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

public record EquipmentDto(int Id, string Name, int RoomId, string Room, int Qty, string Status, DateOnly LastService, DateOnly NextService);

public class EquipmentRequest
{
    [Required(ErrorMessage = "Ekipman adı zorunludur.")]
    public string Name { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Salon seçin.")]
    public int RoomId { get; set; }
    [Range(1, 9999, ErrorMessage = "Adet 1-9999 arasında olmalıdır.")]
    public int Qty { get; set; } = 1;
    [RegularExpression("^(Çalışıyor|Bakımda|Arızalı)$", ErrorMessage = "Durum Çalışıyor, Bakımda veya Arızalı olmalıdır.")]
    public string Status { get; set; } = "Çalışıyor";
    public DateOnly? LastService { get; set; }
    public DateOnly? NextService { get; set; }
}

public record AnnouncementDto(int Id, string Title, string Text, string Tag, bool Pinned, DateOnly Date);

public class AnnouncementRequest
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    public string Title { get; set; } = "";
    [Required(ErrorMessage = "Metin zorunludur.")]
    public string Text { get; set; } = "";
    [RegularExpression("^(Bilgi|Kampanya|Tatil)$", ErrorMessage = "Etiket Bilgi, Kampanya veya Tatil olmalıdır.")]
    public string Tag { get; set; } = "Bilgi";
    public bool Pinned { get; set; }
}

public record OccupancyDto(int SessionId, DateOnly Date, string Time, int LessonTypeId, string Lesson, int RoomId, string Room,
    int Capacity, int Registered, int Waitlisted);
