using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ekipman takibi ve duyurular: bu katkı için tek servis, iki küçük bölüm.
public class OperationsService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<EquipmentDto> GetEquipment()
    {
        var rooms = repository.GetRooms().ToDictionary(x => x.Id, x => x.Name);
        return repository.GetEquipment().Select(x => ToDto(x, rooms)).ToArray();
    }

    public EquipmentDto CreateEquipment(EquipmentRequest request) => ToDto(repository.AddEquipment(Map(0, request)));

    public EquipmentDto UpdateEquipment(int id, EquipmentRequest request)
    {
        if (repository.GetEquipmentItem(id) is null) throw new KeyNotFoundException("Ekipman bulunamadı.");
        var item = Map(id, request);
        repository.UpdateEquipment(item);
        return ToDto(item);
    }

    public void DeleteEquipment(int id)
    {
        if (repository.GetEquipmentItem(id) is null) throw new KeyNotFoundException("Ekipman bulunamadı.");
        repository.DeleteEquipment(id);
    }

    public IReadOnlyList<AnnouncementDto> GetAnnouncements() => repository.GetAnnouncements().Select(ToDto).ToArray();

    public AnnouncementDto CreateAnnouncement(AnnouncementRequest request) =>
        ToDto(repository.AddAnnouncement(new Announcement(0, Text(request.Title, "Başlık", 80), Text(request.Text, "Metin", 240),
            request.Tag, request.Pinned, clock.Today)));

    public AnnouncementDto UpdateAnnouncement(int id, AnnouncementRequest request)
    {
        var old = repository.GetAnnouncement(id) ?? throw new KeyNotFoundException("Duyuru bulunamadı.");
        var item = old with { Title = Text(request.Title, "Başlık", 80), Text = Text(request.Text, "Metin", 240), Tag = request.Tag, Pinned = request.Pinned };
        repository.UpdateAnnouncement(item);
        return ToDto(item);
    }

    public void DeleteAnnouncement(int id)
    {
        if (repository.GetAnnouncement(id) is null) throw new KeyNotFoundException("Duyuru bulunamadı.");
        repository.DeleteAnnouncement(id);
    }

    // Doluluk raporu: her oturum için kontenjan, kayıtlı ve bekleyen sayısı (ısı haritası ve grafikler bunu kullanır).
    public IReadOnlyList<OccupancyDto> GetOccupancy()
    {
        var rooms = repository.GetRooms().ToDictionary(x => x.Id);
        var lessons = repository.GetLessonTypes().ToDictionary(x => x.Id, x => x.Name);
        var counts = repository.GetRegistrations().GroupBy(x => x.SessionId).ToDictionary(g => g.Key, g => g.ToArray());
        return repository.GetSessions().Select(s =>
        {
            var list = counts.GetValueOrDefault(s.Id) ?? [];
            var room = rooms[s.RoomId];
            return new OccupancyDto(s.Id, s.Date, s.Time.ToString("HH.mm"), s.LessonTypeId, lessons[s.LessonTypeId], room.Id, room.Name,
                room.Capacity, list.Count(x => x.Status == "Registered"), list.Count(x => x.Status == "Waitlisted"));
        }).ToArray();
    }

    private Equipment Map(int id, EquipmentRequest r)
    {
        var name = InputRules.Label(r.Name, "Ekipman adı");
        if (repository.GetRoom(r.RoomId) is null) throw new ValidationException("Seçilen salon mevcut değil.");
        var last = r.LastService ?? clock.Today;
        var next = r.NextService ?? last.AddDays(90);
        if (next <= last) throw new ValidationException("Sonraki bakım tarihi son bakım tarihinden sonra olmalıdır.");
        return new Equipment(id, name, r.RoomId, r.Qty, r.Status, last, next);
    }

    private static string Text(string? value, string field, int max)
    {
        var text = value?.Trim() ?? "";
        if (text.Length < 2 || text.Length > max) throw new ValidationException($"{field} boş olamaz; 2-{max} karakter olmalıdır.");
        if (!text.Any(char.IsLetter)) throw new ValidationException($"{field} yalnızca rakamlardan oluşamaz; en az bir harf içermelidir.");
        return text;
    }

    private EquipmentDto ToDto(Equipment e) => ToDto(e, repository.GetRooms().ToDictionary(x => x.Id, x => x.Name));
    private static EquipmentDto ToDto(Equipment e, Dictionary<int, string> rooms) =>
        new(e.Id, e.Name, e.RoomId, rooms.GetValueOrDefault(e.RoomId, "—"), e.Qty, e.Status, e.LastService, e.NextService);
    private static AnnouncementDto ToDto(Announcement a) => new(a.Id, a.Title, a.Text, a.Tag, a.Pinned, a.Date);
}
