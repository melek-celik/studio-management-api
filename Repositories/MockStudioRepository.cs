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
    public Room AddRoom(string name)
    {
        lock (gate)
        {
            var room = new Room(nextRoomId++, name);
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
    public void DeleteSession(int id) { lock (gate) sessions.RemoveAll(x => x.Id == id); }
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
}
