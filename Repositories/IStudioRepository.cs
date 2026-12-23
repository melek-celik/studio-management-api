using StudioManagement.Models;

namespace StudioManagement.Repositories;

public interface IStudioRepository
{
    IReadOnlyList<Room> GetRooms();
    Room? GetRoom(int id);
    Room AddRoom(string name, int capacity);
    void UpdateRoom(Room room);
    void DeleteRoom(int id);
    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    void UpdateTrainer(Trainer trainer);
    void RenameTrainer(int id, string name);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void DeleteTrainer(int id);
    IReadOnlyList<LessonType> GetLessonTypes();
    LessonType? GetLessonType(int id);
    LessonType AddLessonType(string name);
    void DeleteLessonType(int id);
    void RenameLessonType(int id, string name);
    IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null);
    Session? GetSession(int id);
    Session AddSession(Session session);
    void UpdateSession(Session session);
    void DeleteSession(int id);
    IReadOnlyList<Member> GetMembers();
    Member? GetMember(int id);
    Member AddMember(string name);
    void UpdateMemberName(int id, string name);
    void UpdateMonthlyFee(int id, decimal amount);
    void DeleteMember(int id);
    IReadOnlyList<Enrollment> GetEnrollments(int memberId);
    void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds);
    MembershipDue? GetDue(int memberId, string period);
    void SaveDue(MembershipDue due);
    void DeleteDue(int memberId, string period);
    IReadOnlyList<MembershipDue> GetDues(string period);
    IReadOnlyList<MembershipDue> GetMemberDues(int memberId);
    CollectionTotals GetCollectionTotals(DateOnly from, DateOnly to);
    IReadOnlyList<Equipment> GetEquipment();
    Equipment? GetEquipmentItem(int id);
    Equipment AddEquipment(Equipment item);
    void UpdateEquipment(Equipment item);
    void DeleteEquipment(int id);
    IReadOnlyList<Announcement> GetAnnouncements();
    Announcement? GetAnnouncement(int id);
    Announcement AddAnnouncement(Announcement item);
    void UpdateAnnouncement(Announcement item);
    void DeleteAnnouncement(int id);
    IReadOnlyList<Registration> GetRegistrations();
    // Kontenjan doluysa "Waitlisted" olarak kaydeder. Kontrol ve ekleme tek adımdır.
    // waitlistOnly: yalnızca doluysa bekleme listesine alır; boş yer varsa ConflictException fırlatır.
    Registration AddRegistration(int memberId, int sessionId, bool waitlistOnly = false);
    // Kayıtlı üye çıkarsa bekleyen ilk üye kayda alınır.
    void RemoveRegistration(int memberId, int sessionId);
}
