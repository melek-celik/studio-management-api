using StudioManagement.Models;

namespace StudioManagement.Repositories;

public interface IStudioRepository
{
    IReadOnlyList<Room> GetRooms();
    Room? GetRoom(int id);
    Room AddRoom(string name);
    void DeleteRoom(int id);
    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    void UpdateTrainer(Trainer trainer);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void DeleteTrainer(int id);
    IReadOnlyList<LessonType> GetLessonTypes();
    LessonType? GetLessonType(int id);
    LessonType AddLessonType(string name);
    void DeleteLessonType(int id);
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
}
