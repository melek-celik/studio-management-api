using System.Globalization;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

public class MockStudioRepository : IStudioRepository
{
    private readonly object gate = new();
    private readonly List<Room> rooms = [new(1, "Reformer Salonu"), new(2, "Denge Salonu"), new(3, "Hareket Salonu")];
    private readonly List<Trainer> trainers = [new(1, "Ece", 600), new(2, "Deniz", 550), new(3, "Mert", 650), new(4, "İpek", 500)];
    private readonly List<LessonType> lessonTypes = [new(1, "Reformer Pilates"), new(2, "Denge & Core"), new(3, "Hareket & Mobilite")];
    // Başlangıç üyeleri: UI'daki "Ders Kayıtları" sayfasındaki isimlerle aynıdır (aynı sıra, 1. üye = m-1).
    // Böylece iki ekranda da aynı kişiler görünür; "Yeni üye" ile eklenenler 17'den devam eder.
    private static readonly string[] seedMemberNames =
    [
        "Ada Yılmaz", "Can Demir", "Ela Kaya", "Mina Şahin",
        "Ali Çelik", "Ege Aydın", "Su Öztürk", "Arda Koç",
        "Nil Arslan", "Lara Doğan", "Mert Kılıç", "Ekin Aslan",
        "Kaan Polat", "Melis Güneş", "Eylül Tekin", "Gül Erdem"
    ];
    private readonly List<Member> members = seedMemberNames
        .Select((name, index) => new Member(index + 1, name, 1800)).ToList();
    private readonly List<Enrollment> enrollments = Enumerable.Range(1, seedMemberNames.Length)
        .Select(id => new Enrollment(id, (id - 1) % 3 + 1)).ToList();
    private readonly List<Session> sessions;
    private readonly List<MembershipDue> dues;
    private readonly List<Registration> registrations = [];
    private int nextSessionId = 5;
    private int nextMemberId = 17;
    private int nextRoomId = 4;
    private int nextTrainerId = 5;
    private int nextLessonTypeId = 4;
    private readonly StudioClock clock;
    private readonly bool dailyDemoDates;
    private readonly DateOnly seedDate;

    public MockStudioRepository(StudioClock clock, bool dailyDemoDates = false)
    {
        this.clock = clock;
        this.dailyDemoDates = dailyDemoDates;
        var today = clock.Today;
        seedDate = today;
        sessions = [
            new(1, today, new TimeOnly(17, 0), 1, 1, 1),
            new(2, today, new TimeOnly(18, 0), 2, 2, 2),
            new(3, today.AddDays(1), new TimeOnly(10, 0), 3, 3, 3),
            new(4, today.AddDays(-1), new TimeOnly(16, 0), 1, 1, 4)
        ];
        dues = [];
    }

    // Kopya listeler ve değiştirilemez record'lar, verinin dışarıdan değiştirilmesini önler.
    public IReadOnlyList<Room> GetRooms() { lock (gate) return rooms.ToArray(); }
    public Room? GetRoom(int id) { lock (gate) return rooms.Find(x => x.Id == id); }
    public Room AddRoom(string name, int capacity)
    {
        lock (gate)
        {
            var room = new Room(nextRoomId++, name, capacity);
            rooms.Add(room);
            return room;
        }
    }
    public void DeleteRoom(int id) { lock (gate) rooms.RemoveAll(x => x.Id == id); }
    public IReadOnlyList<LessonType> GetLessonTypes() { lock (gate) return lessonTypes.ToArray(); }
    public LessonType? GetLessonType(int id) { lock (gate) return lessonTypes.Find(x => x.Id == id); }
    public LessonType AddLessonType(string name)
    {
        lock (gate)
        {
            var lessonType = new LessonType(nextLessonTypeId++, name);
            lessonTypes.Add(lessonType);
            return lessonType;
        }
    }
    public void DeleteLessonType(int id) { lock (gate) lessonTypes.RemoveAll(x => x.Id == id); }
    public IReadOnlyList<Trainer> GetTrainers() { lock (gate) return trainers.ToArray(); }
    public Trainer? GetTrainer(int id) { lock (gate) return trainers.Find(x => x.Id == id); }
    public void UpdateTrainer(Trainer trainer)
    {
        lock (gate) trainers[trainers.FindIndex(x => x.Id == trainer.Id)] = trainer;
    }
    public Trainer AddTrainer(string name, decimal hourlyFee)
    {
        lock (gate)
        {
            var trainer = new Trainer(nextTrainerId++, name, hourlyFee);
            trainers.Add(trainer);
            return trainer;
        }
    }
    public void DeleteTrainer(int id) { lock (gate) trainers.RemoveAll(x => x.Id == id); }
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        lock (gate) return sessions.Select(x => dailyDemoDates
            ? x with { Date = clock.Today.AddDays(x.Date.DayNumber - seedDate.DayNumber) } : x)
            .Where(x => (!date.HasValue || x.Date == date) &&
            (!roomId.HasValue || x.RoomId == roomId)).OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public Session? GetSession(int id) { lock (gate) return sessions.Find(x => x.Id == id); }
    public Session AddSession(Session session)
    {
        lock (gate)
        {
            var saved = session with { Id = nextSessionId++ };
            sessions.Add(saved);
            return saved;
        }
    }
    public void UpdateSession(Session session)
    {
        lock (gate) sessions[sessions.FindIndex(x => x.Id == session.Id)] = session;
    }
    public void DeleteSession(int id)
    {
        lock (gate)
        {
            sessions.RemoveAll(x => x.Id == id);
            registrations.RemoveAll(x => x.SessionId == id);
        }
    }
    public IReadOnlyList<Member> GetMembers() { lock (gate) return members.ToArray(); }
    public Member? GetMember(int id) { lock (gate) return members.Find(x => x.Id == id); }
    public Member AddMember(string name)
    {
        lock (gate)
        {
            var member = new Member(nextMemberId++, name, 0);
            members.Add(member);
            return member;
        }
    }
    public void UpdateMemberName(int id, string name)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { Name = name };
        }
    }
    public void UpdateMonthlyFee(int id, decimal amount)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { MonthlyFee = amount };
        }
    }
    // Üye silinince ders kayıtları ve aidat kayıtları da silinir.
    public void DeleteMember(int id)
    {
        lock (gate)
        {
            members.RemoveAll(x => x.Id == id);
            enrollments.RemoveAll(x => x.MemberId == id);
            dues.RemoveAll(x => x.MemberId == id);
            registrations.RemoveAll(x => x.MemberId == id);
        }
    }
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId)
    {
        lock (gate) return enrollments.Where(x => x.MemberId == memberId).ToArray();
    }
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == memberId);
            enrollments.AddRange(lessonTypeIds.Select(id => new Enrollment(memberId, id)));
        }
    }
    public MembershipDue? GetDue(int memberId, string period)
    {
        lock (gate) return dues.Find(x => x.MemberId == memberId && x.Period == period);
    }
    public void SaveDue(MembershipDue due)
    {
        lock (gate)
        {
            dues.RemoveAll(x => x.MemberId == due.MemberId && x.Period == due.Period);
            dues.Add(due);
        }
    }

    private readonly List<Equipment> equipment = [];
    private readonly List<Announcement> announcements = [];
    private int nextEquipmentId = 1, nextAnnouncementId = 1;
    public IReadOnlyList<Equipment> GetEquipment() { lock (gate) return equipment.ToArray(); }
    public Equipment? GetEquipmentItem(int id) { lock (gate) return equipment.Find(x => x.Id == id); }
    public Equipment AddEquipment(Equipment e) { lock (gate) { var s = e with { Id = nextEquipmentId++ }; equipment.Add(s); return s; } }
    public void UpdateEquipment(Equipment e) { lock (gate) equipment[equipment.FindIndex(x => x.Id == e.Id)] = e; }
    public void DeleteEquipment(int id) { lock (gate) equipment.RemoveAll(x => x.Id == id); }
    public IReadOnlyList<Announcement> GetAnnouncements() { lock (gate) return announcements.OrderByDescending(x => x.Pinned).ThenByDescending(x => x.Date).ThenByDescending(x => x.Id).ToArray(); }
    public Announcement? GetAnnouncement(int id) { lock (gate) return announcements.Find(x => x.Id == id); }
    public Announcement AddAnnouncement(Announcement a) { lock (gate) { var s = a with { Id = nextAnnouncementId++ }; announcements.Add(s); return s; } }
    public void UpdateAnnouncement(Announcement a) { lock (gate) announcements[announcements.FindIndex(x => x.Id == a.Id)] = a; }
    public void DeleteAnnouncement(int id) { lock (gate) announcements.RemoveAll(x => x.Id == id); }
    public void UpdateRoom(Room room) { lock (gate) rooms[rooms.FindIndex(x => x.Id == room.Id)] = room; }
    public void RenameTrainer(int id, string name)
    {
        lock (gate) { var i = trainers.FindIndex(x => x.Id == id); trainers[i] = trainers[i] with { Name = name }; }
    }
    public void RenameLessonType(int id, string name)
    {
        lock (gate) { var i = lessonTypes.FindIndex(x => x.Id == id); lessonTypes[i] = lessonTypes[i] with { Name = name }; }
    }
    public void DeleteDue(int memberId, string period) { lock (gate) dues.RemoveAll(x => x.MemberId == memberId && x.Period == period); }
    public IReadOnlyList<MembershipDue> GetMemberDues(int memberId) { lock (gate) return dues.Where(x => x.MemberId == memberId).OrderByDescending(x => x.Period).ToArray(); }
    public IReadOnlyList<MembershipDue> GetDues(string period) { lock (gate) return dues.Where(x => x.Period == period).ToArray(); }
    public CollectionTotals GetCollectionTotals(DateOnly from, DateOnly to)
    {
        lock (gate)
        {
            var paid = dues.Where(x => x.IsPaid && x.PaidAt >= from && x.PaidAt <= to).ToArray();
            var pending = dues.Where(x => !x.IsPaid && x.DueDate <= to).ToArray();
            return new(paid.Sum(x => x.Amount), paid.Length, pending.Sum(x => x.Amount), pending.Length);
        }
    }
    public IReadOnlyList<Registration> GetRegistrations() { lock (gate) return registrations.ToArray(); }
    public Registration AddRegistration(int memberId, int sessionId, bool waitlistOnly = false)
    {
        lock (gate)
        {
            if (registrations.Any(x => x.MemberId == memberId && x.SessionId == sessionId))
                throw new ConflictException("Bu üye bu oturuma zaten kayıtlı.");
            var session = sessions.Single(x => x.Id == sessionId);
            var capacity = rooms.Single(x => x.Id == session.RoomId).Capacity;
            var full = registrations.Count(x => x.SessionId == sessionId && x.Status == "Registered") >= capacity;
            if (waitlistOnly && !full)
                throw new ConflictException("Bu oturumda boş yer var; bekleme listesine almaya gerek yok. Üyeyi Ders Kayıtları sayfasından kaydedin.");
            var saved = new Registration(memberId, sessionId, full ? "Waitlisted" : "Registered");
            registrations.Add(saved);
            return saved;
        }
    }
    public void RemoveRegistration(int memberId, int sessionId)
    {
        lock (gate)
        {
            var found = registrations.Find(x => x.MemberId == memberId && x.SessionId == sessionId)
                ?? throw new KeyNotFoundException("Ders kaydı bulunamadı.");
            registrations.Remove(found);
            if (found.Status != "Registered") return;
            var next = registrations.FindIndex(x => x.SessionId == sessionId && x.Status == "Waitlisted");
            if (next >= 0) registrations[next] = registrations[next] with { Status = "Registered" };
        }
    }
}
