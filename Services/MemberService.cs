using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

public class MemberService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<MemberDto> GetMembers() => repository.GetMembers().Select(ToDto).ToArray();
    public MemberDto GetById(int id) => ToDto(FindMember(id));
    public MemberDto Create(MemberRequest request) => ToDto(repository.AddMember(ValidateName(request.Name)));

    public MemberDto Update(int id, MemberRequest request)
    {
        FindMember(id);
        repository.UpdateMemberName(id, ValidateName(request.Name));
        return GetById(id);
    }

    public void Delete(int id)
    {
        FindMember(id);
        // Üyenin yerleri boşalınca bekleme listesindeki sıradaki üyeler kayda alınır.
        foreach (var registration in repository.GetRegistrations().Where(x => x.MemberId == id))
            repository.RemoveRegistration(id, registration.SessionId);
        repository.DeleteMember(id);
    }

    public MemberLessonsDto GetLessons(int id)
    {
        FindMember(id);
        var ids = repository.GetEnrollments(id).Select(x => x.LessonTypeId).ToHashSet();
        var lessons = repository.GetLessonTypes().Where(x => ids.Contains(x.Id))
            .Select(x => new LookupDto(x.Id, x.Name)).ToArray();
        return new MemberLessonsDto(id, lessons);
    }

    public MemberLessonsDto UpdateLessons(int id, MemberLessonsRequest request)
    {
        FindMember(id);
        var ids = request.LessonTypeIds ?? throw new ValidationException("lessonTypeIds dizisi zorunludur.");
        if (ids.Distinct().Count() != ids.Length)
            throw new ValidationException("Aynı ders türü birden fazla kez seçilemez.");
        var validIds = repository.GetLessonTypes().Select(x => x.Id).ToHashSet();
        if (ids.Any(x => !validIds.Contains(x))) throw new ValidationException("Seçilen ders türlerinden biri mevcut değil.");
        repository.ReplaceEnrollments(id, ids);
        return GetLessons(id);
    }

    public MonthlyFeeDto GetMonthlyFee(int id) => new(id, FindMember(id).MonthlyFee, "TRY");

    public MonthlyFeeDto UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        FindMember(id);
        repository.UpdateMonthlyFee(id, InputRules.Money(request.MonthlyFee, "Aylık aidat"));
        return GetMonthlyFee(id);
    }

    public MembershipDueDto GetDue(int id, string period)
    {
        var member = FindMember(id);
        ValidatePeriod(period);
        var due = repository.GetDue(id, period);
        // Kayıt yoksa sadece önerilen tutar gösterilir; ödeme yapılmış sayılmaz.
        return new MembershipDueDto(id, period, due?.Amount ?? member.MonthlyFee,
            due?.IsPaid ?? false, due is not null, "TRY", due?.DueDate, due?.PaidAt);
    }

    // Üye detay sayfası için: üyenin kayıtlı tüm aidatları (yeni dönem üstte).
    public IReadOnlyList<MembershipDueDto> GetMemberDues(int id)
    {
        FindMember(id);
        return repository.GetMemberDues(id)
            .Select(d => new MembershipDueDto(id, d.Period, d.Amount, d.IsPaid, true, "TRY", d.DueDate, d.PaidAt)).ToArray();
    }

    public IReadOnlyList<DueListItemDto> GetDues(string period)
    {
        ValidatePeriod(period);
        var dues = repository.GetDues(period).ToDictionary(x => x.MemberId);
        return repository.GetMembers().Select(m =>
        {
            var due = dues.GetValueOrDefault(m.Id);
            return new DueListItemDto(m.Id, m.Name, period, due?.Amount ?? m.MonthlyFee,
                due?.IsPaid ?? false, due is not null, due?.DueDate, due?.PaidAt);
        }).ToArray();
    }

    public MembershipDueDto UpdateDue(int id, string period, MembershipDueRequest request)
    {
        FindMember(id);
        ValidatePeriod(period);
        var amount = InputRules.Money(request.Amount, "Dönem tutarı");
        if (request.IsPaid is null) throw new ValidationException("isPaid alanı zorunludur.");
        var old = repository.GetDue(id, period);
        var dueDate = request.DueDate ?? old?.DueDate ?? DateOnly.Parse(period + "-01", CultureInfo.InvariantCulture);
        // Tahsilat tarihi ilk "ödendi" anında yazılır; ödeme geri alınırsa silinir.
        DateOnly? paidAt = request.IsPaid.Value ? old?.PaidAt ?? clock.Today : null;
        repository.SaveDue(new MembershipDue(id, period, amount, request.IsPaid.Value, dueDate, paidAt));
        return GetDue(id, period);
    }

    public void DeleteDue(int id, string period)
    {
        FindMember(id);
        ValidatePeriod(period);
        if (repository.GetDue(id, period) is null) throw new KeyNotFoundException("Aidat kaydı bulunamadı.");
        repository.DeleteDue(id, period);
    }

    public CollectionReportDto GetCollections(string type, DateOnly? date)
    {
        var day = date ?? clock.Today;
        DateOnly from, to;
        if (type == "weekly")
        {
            from = day.AddDays(-(((int)day.DayOfWeek + 6) % 7)); // Pazartesi
            to = from.AddDays(6);
        }
        else if (type == "monthly")
        {
            from = new DateOnly(day.Year, day.Month, 1);
            to = from.AddMonths(1).AddDays(-1);
        }
        else throw new ValidationException("type yalnızca weekly veya monthly olabilir.");
        var t = repository.GetCollectionTotals(from, to);
        return new CollectionReportDto(type, from, to, t.Collected, t.PaidCount, t.Pending, t.PendingCount, "TRY");
    }

    private Member FindMember(int id) => repository.GetMember(id) ?? throw new KeyNotFoundException("Üye bulunamadı.");
    private static MemberDto ToDto(Member member) => new(member.Id, member.Name);

    private static string ValidateName(string? name) => InputRules.PersonName(name, "Üye adı");

    private static void ValidatePeriod(string period)
    {
        if (period.Length != 7 || !DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ValidationException("Dönem yyyy-MM biçiminde olmalıdır; örnek: 2026-12.");
    }
}
