using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

public class SessionService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<TodaySessionDto> GetToday()
    {
        return repository.GetSessions(clock.Today)
            .Select(ToDto)
            .Select(x => new TodaySessionDto(x.Id, x.Time, x.Lesson, x.Room, x.Trainer))
            .ToArray();
    }

    public IReadOnlyList<SessionDto> GetSessions(DateOnly? date, int? roomId)
    {
        if (roomId.HasValue && roomId <= 0)
            throw new ValidationException("Salon kimliği pozitif olmalıdır.");
        if (roomId.HasValue && !repository.GetRooms().Any(x => x.Id == roomId))
            throw new KeyNotFoundException("Salon bulunamadı.");
        return repository.GetSessions(date, roomId).Select(ToDto).ToArray();
    }

    public SessionDto GetById(int id) => ToDto(repository.GetSession(id)
        ?? throw new KeyNotFoundException("Oturum bulunamadı."));

    public SessionDto Create(SessionRequest request)
    {
        var session = ValidateAndMap(0, request);
        return ToDto(repository.AddSession(session));
    }

    public SessionDto Update(int id, SessionRequest request)
    {
        if (repository.GetSession(id) is null) throw new KeyNotFoundException("Oturum bulunamadı.");
        var session = ValidateAndMap(id, request);
        repository.UpdateSession(session);
        return ToDto(session);
    }

    public void Delete(int id)
    {
        if (repository.GetSession(id) is null) throw new KeyNotFoundException("Oturum bulunamadı.");
        repository.DeleteSession(id);
    }

    public IReadOnlyList<RegistrationDto> GetRegistrations()
    {
        var sessions = repository.GetSessions().Select(ToDto).ToDictionary(x => x.Id);
        var members = repository.GetMembers().ToDictionary(x => x.Id);
        return repository.GetRegistrations().Select(x => ToRegistrationDto(x, members[x.MemberId].Name, sessions[x.SessionId])).ToArray();
    }

    public RegistrationDto Register(RegistrationRequest request)
    {
        var member = repository.GetMember(request.MemberId) ?? throw new KeyNotFoundException("Üye bulunamadı.");
        var session = GetById(request.SessionId);
        return ToRegistrationDto(repository.AddRegistration(member.Id, session.Id, request.WaitlistOnly), member.Name, session);
    }

    public void Unregister(int sessionId, int memberId) => repository.RemoveRegistration(memberId, sessionId);

    private static RegistrationDto ToRegistrationDto(Registration r, string member, SessionDto s) =>
        new(r.MemberId, member, s.Id, s.Date, s.Time, s.Lesson, s.Room, r.Status);

    private Session ValidateAndMap(int id, SessionRequest request)
    {
        if (request.Date is null || request.Date == DateOnly.MinValue)
            throw new ValidationException("Geçerli bir tarih girin (yyyy-MM-dd).");
        if (!TimeOnly.TryParseExact(request.Time, "HH.mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ValidationException("Saat HH.mm biçiminde olmalıdır; örnek: 17.00.");
        if (!repository.GetLessonTypes().Any(x => x.Id == request.LessonTypeId))
            throw new ValidationException("Seçilen ders türü mevcut değil.");
        if (!repository.GetRooms().Any(x => x.Id == request.RoomId))
            throw new ValidationException("Seçilen salon mevcut değil.");
        if (repository.GetTrainer(request.TrainerId) is null)
            throw new ValidationException("Seçilen eğitmen mevcut değil.");
        if (repository.GetSessions(request.Date.Value, request.RoomId).Any(x => x.Id != id && x.Time == time))
            throw new ConflictException("Bu salonda aynı tarih ve saatte başka bir oturum var.");
        return new Session(id, request.Date.Value, time, request.LessonTypeId, request.RoomId, request.TrainerId);
    }

    private SessionDto ToDto(Session session)
    {
        var lesson = repository.GetLessonTypes().Single(x => x.Id == session.LessonTypeId);
        var room = repository.GetRooms().Single(x => x.Id == session.RoomId);
        var trainer = repository.GetTrainer(session.TrainerId)!;
        return new SessionDto(session.Id, session.Date, session.Time.ToString("HH.mm", CultureInfo.InvariantCulture),
            lesson.Id, lesson.Name, room.Id, room.Name, trainer.Id, trainer.Name);
    }
}
