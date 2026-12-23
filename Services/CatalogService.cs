using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

public class CatalogService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetRooms()
    {
        return repository.GetRooms()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public IReadOnlyList<LookupDto> GetTrainers()
    {
        return repository.GetTrainers()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public IReadOnlyList<LookupDto> GetLessonTypes()
    {
        return repository.GetLessonTypes()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public TrainerFeeDto GetTrainerFee(int id)
    {
        var trainer = repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
        return new TrainerFeeDto(trainer.Id, trainer.HourlyFee, "TRY");
    }

    public TrainerFeeDto UpdateTrainerFee(int id, TrainerFeeRequest request)
    {
        var trainer = repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
        var amount = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        repository.UpdateTrainer(trainer with { HourlyFee = amount });
        return GetTrainerFee(id);
    }

    public LookupDto AddRoom(NamedRequest request)
    {
        var name = InputRules.Label(request.Name, "Salon adı");
        if (repository.GetRooms().Any(x => SameName(x.Name, name))) throw new ConflictException("Bu isimde bir salon zaten var.");
        var room = repository.AddRoom(name);
        return new LookupDto(room.Id, room.Name);
    }

    public void DeleteRoom(int id)
    {
        if (repository.GetRoom(id) is null) throw new KeyNotFoundException("Salon bulunamadı.");
        if (repository.GetSessions().Any(x => x.RoomId == id))
            throw new ConflictException("Bu salonda planlanmış oturumlar var; önce oturumları silin.");
        repository.DeleteRoom(id);
    }

    public LookupDto AddTrainer(TrainerRequest request)
    {
        var name = InputRules.PersonName(request.Name, "Eğitmen adı");
        var fee = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        if (repository.GetTrainers().Any(x => SameName(x.Name, name))) throw new ConflictException("Bu isimde bir eğitmen zaten var.");
        var trainer = repository.AddTrainer(name, fee);
        return new LookupDto(trainer.Id, trainer.Name);
    }

    public void DeleteTrainer(int id)
    {
        if (repository.GetTrainer(id) is null) throw new KeyNotFoundException("Eğitmen bulunamadı.");
        if (repository.GetSessions().Any(x => x.TrainerId == id))
            throw new ConflictException("Bu eğitmenin planlanmış oturumları var; önce oturumları silin.");
        repository.DeleteTrainer(id);
    }

    public LookupDto AddLessonType(NamedRequest request)
    {
        var name = InputRules.Label(request.Name, "Ders türü adı");
        if (repository.GetLessonTypes().Any(x => SameName(x.Name, name))) throw new ConflictException("Bu isimde bir ders türü zaten var.");
        var lessonType = repository.AddLessonType(name);
        return new LookupDto(lessonType.Id, lessonType.Name);
    }

    public void DeleteLessonType(int id)
    {
        if (repository.GetLessonType(id) is null) throw new KeyNotFoundException("Ders türü bulunamadı.");
        if (repository.GetSessions().Any(x => x.LessonTypeId == id))
            throw new ConflictException("Bu ders türünde planlanmış oturumlar var; önce oturumları silin.");
        if (repository.GetMembers().Any(m => repository.GetEnrollments(m.Id).Any(e => e.LessonTypeId == id)))
            throw new ConflictException("Bu ders türüne kayıtlı üyeler var; önce üyelerin derslerinden çıkarın.");
        repository.DeleteLessonType(id);
    }

    private static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
