using Npgsql;
using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Aynı sözleşme ve modeller: Controller / Service / DTO katmanları değişmez.
public class PostgresStudioRepository(NpgsqlDataSource dataSource) : IStudioRepository
{
    public void CheckConnection()
    {
        using var command = dataSource.CreateCommand("""
            SELECT id, name, capacity FROM studio.rooms LIMIT 0;
            SELECT id, name, hourly_fee FROM studio.trainers LIMIT 0;
            SELECT id, name FROM studio.lesson_types LIMIT 0;
            SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions LIMIT 0;
            SELECT id, name, monthly_fee FROM studio.members LIMIT 0;
            SELECT member_id, lesson_type_id FROM studio.enrollments LIMIT 0;
            SELECT member_id, period, amount, is_paid, due_date, paid_at FROM studio.membership_dues LIMIT 0;
            SELECT member_id, session_id, status, created_at FROM studio.session_registrations LIMIT 0;
            SELECT id, name, room_id, qty, status, last_service, next_service FROM studio.equipment LIMIT 0;
            SELECT id, title, body, tag, pinned, published_on FROM studio.announcements LIMIT 0;
            """);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<Room> GetRooms() => Query("SELECT id, name, capacity FROM studio.rooms ORDER BY id", ReadRoom);
    public Room? GetRoom(int id) => Query("SELECT id, name, capacity FROM studio.rooms WHERE id = @id",
        ReadRoom, ("id", id)).SingleOrDefault();
    public Room AddRoom(string name, int capacity) => Query(
        "INSERT INTO studio.rooms (name, capacity) VALUES (@name, @capacity) RETURNING id, name, capacity",
        ReadRoom, ("name", name), ("capacity", capacity)).Single();
    public void UpdateRoom(Room room) => Update("UPDATE studio.rooms SET name = @name, capacity = @capacity WHERE id = @id",
        ("name", room.Name), ("capacity", room.Capacity), ("id", room.Id));
    private static Room ReadRoom(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetInt32(2));
    public void RenameTrainer(int id, string name) => Update("UPDATE studio.trainers SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void RenameLessonType(int id, string name) => Update("UPDATE studio.lesson_types SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void DeleteRoom(int id) => Update("DELETE FROM studio.rooms WHERE id = @id", ("id", id));
    public IReadOnlyList<Trainer> GetTrainers() => Query("SELECT id, name, hourly_fee FROM studio.trainers ORDER BY id", ReadTrainer);
    public Trainer? GetTrainer(int id) => Query("SELECT id, name, hourly_fee FROM studio.trainers WHERE id = @id",
        ReadTrainer, ("id", id)).SingleOrDefault();
    public void UpdateTrainer(Trainer trainer) => Update("UPDATE studio.trainers SET hourly_fee = @fee WHERE id = @id",
        ("fee", trainer.HourlyFee), ("id", trainer.Id));
    public Trainer AddTrainer(string name, decimal hourlyFee) => Query(
        "INSERT INTO studio.trainers (name, hourly_fee) VALUES (@name, @fee) RETURNING id, name, hourly_fee",
        ReadTrainer, ("name", name), ("fee", hourlyFee)).Single();
    public void DeleteTrainer(int id) => Update("DELETE FROM studio.trainers WHERE id = @id", ("id", id));
    public LessonType? GetLessonType(int id) => Query("SELECT id, name FROM studio.lesson_types WHERE id = @id",
        row => new LessonType(row.GetInt32(0), row.GetString(1)), ("id", id)).SingleOrDefault();
    public LessonType AddLessonType(string name) => Query("INSERT INTO studio.lesson_types (name) VALUES (@name) RETURNING id, name",
        row => new LessonType(row.GetInt32(0), row.GetString(1)), ("name", name)).Single();
    public void DeleteLessonType(int id) => Update("DELETE FROM studio.lesson_types WHERE id = @id", ("id", id));
    public IReadOnlyList<LessonType> GetLessonTypes() => Query("SELECT id, name FROM studio.lesson_types ORDER BY id",
        row => new LessonType(row.GetInt32(0), row.GetString(1)));

    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        var sql = "SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions WHERE true";
        var parameters = new List<(string, object)>();
        if (date.HasValue) { sql += " AND session_date = @date"; parameters.Add(("date", date.Value)); }
        if (roomId.HasValue) { sql += " AND room_id = @room"; parameters.Add(("room", roomId.Value)); }
        return Query(sql + " ORDER BY session_date, start_time, id", ReadSession, parameters.ToArray());
    }
    public Session? GetSession(int id) => Query("""
        SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id
        FROM studio.sessions WHERE id = @id
        """, ReadSession, ("id", id)).SingleOrDefault();
    public Session AddSession(Session session) => Query("""
        INSERT INTO studio.sessions (session_date, start_time, lesson_type_id, room_id, trainer_id)
        VALUES (@date, @time, @lesson, @room, @trainer)
        RETURNING id, session_date, start_time, lesson_type_id, room_id, trainer_id
        """, ReadSession, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId)).Single();
    public void UpdateSession(Session session) => Update("""
        UPDATE studio.sessions SET session_date = @date, start_time = @time,
        lesson_type_id = @lesson, room_id = @room, trainer_id = @trainer WHERE id = @id
        """, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId), ("id", session.Id));

    public void DeleteSession(int id) => Update("DELETE FROM studio.sessions WHERE id = @id", ("id", id));

    public IReadOnlyList<Member> GetMembers() => Query("SELECT id, name, monthly_fee FROM studio.members ORDER BY id", ReadMember);
    public Member? GetMember(int id) => Query("SELECT id, name, monthly_fee FROM studio.members WHERE id = @id",
        ReadMember, ("id", id)).SingleOrDefault();
    public Member AddMember(string name) => Query("""
        INSERT INTO studio.members (name, monthly_fee) VALUES (@name, 0)
        RETURNING id, name, monthly_fee
        """, ReadMember, ("name", name)).Single();
    public void UpdateMemberName(int id, string name) => Update("UPDATE studio.members SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void UpdateMonthlyFee(int id, decimal amount) => Update("UPDATE studio.members SET monthly_fee = @amount WHERE id = @id",
        ("amount", amount), ("id", id));

    // Üye silinince önce aidat ve ders kayıtları, sonra üye aynı transaction içinde silinir.
    public void DeleteMember(int id)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var sql in new[] { "DELETE FROM studio.membership_dues WHERE member_id = @id", "DELETE FROM studio.enrollments WHERE member_id = @id" })
        {
            using var child = new NpgsqlCommand(sql, connection, transaction);
            child.Parameters.AddWithValue("id", id);
            child.ExecuteNonQuery();
        }
        using var member = new NpgsqlCommand("DELETE FROM studio.members WHERE id = @id", connection, transaction);
        member.Parameters.AddWithValue("id", id);
        if (member.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Üye bulunamadı.");
        transaction.Commit();
    }

    public IReadOnlyList<Enrollment> GetEnrollments(int memberId) => Query("""
        SELECT member_id, lesson_type_id FROM studio.enrollments WHERE member_id = @id ORDER BY lesson_type_id
        """, row => new Enrollment(row.GetInt32(0), row.GetInt32(1)), ("id", memberId));

    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        // Aynı üyenin iki eşzamanlı değişikliği birbirinin derslerini karıştırmaz.
        using var memberLock = new NpgsqlCommand("SELECT id FROM studio.members WHERE id = @id FOR UPDATE", connection, transaction);
        memberLock.Parameters.AddWithValue("id", memberId);
        if (memberLock.ExecuteScalar() is null) throw new KeyNotFoundException("Üye bulunamadı.");
        using var delete = new NpgsqlCommand("DELETE FROM studio.enrollments WHERE member_id = @id", connection, transaction);
        delete.Parameters.AddWithValue("id", memberId);
        delete.ExecuteNonQuery();
        foreach (var lessonId in lessonTypeIds)
        {
            using var insert = new NpgsqlCommand("INSERT INTO studio.enrollments (member_id, lesson_type_id) VALUES (@member, @lesson)", connection, transaction);
            insert.Parameters.AddWithValue("member", memberId);
            insert.Parameters.AddWithValue("lesson", lessonId);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private const string EquipmentColumns = "id, name, room_id, qty, status, last_service, next_service";
    private static Equipment ReadEquipment(NpgsqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3),
        r.GetString(4), r.GetFieldValue<DateOnly>(5), r.GetFieldValue<DateOnly>(6));
    public IReadOnlyList<Equipment> GetEquipment() => Query($"SELECT {EquipmentColumns} FROM studio.equipment ORDER BY id", ReadEquipment);
    public Equipment? GetEquipmentItem(int id) => Query($"SELECT {EquipmentColumns} FROM studio.equipment WHERE id = @id", ReadEquipment, ("id", id)).SingleOrDefault();
    public Equipment AddEquipment(Equipment e) => Query($"""
        INSERT INTO studio.equipment (name, room_id, qty, status, last_service, next_service)
        VALUES (@name, @room, @qty, @status, @last, @next) RETURNING {EquipmentColumns}
        """, ReadEquipment, ("name", e.Name), ("room", e.RoomId), ("qty", e.Qty), ("status", e.Status),
        ("last", e.LastService), ("next", e.NextService)).Single();
    public void UpdateEquipment(Equipment e) => Update("""
        UPDATE studio.equipment SET name = @name, room_id = @room, qty = @qty, status = @status,
        last_service = @last, next_service = @next WHERE id = @id
        """, ("name", e.Name), ("room", e.RoomId), ("qty", e.Qty), ("status", e.Status),
        ("last", e.LastService), ("next", e.NextService), ("id", e.Id));
    public void DeleteEquipment(int id) => Update("DELETE FROM studio.equipment WHERE id = @id", ("id", id));

    private const string AnnouncementColumns = "id, title, body, tag, pinned, published_on";
    private static Announcement ReadAnnouncement(NpgsqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetString(2),
        r.GetString(3), r.GetBoolean(4), r.GetFieldValue<DateOnly>(5));
    public IReadOnlyList<Announcement> GetAnnouncements() => Query(
        $"SELECT {AnnouncementColumns} FROM studio.announcements ORDER BY pinned DESC, published_on DESC, id DESC", ReadAnnouncement);
    public Announcement? GetAnnouncement(int id) => Query($"SELECT {AnnouncementColumns} FROM studio.announcements WHERE id = @id",
        ReadAnnouncement, ("id", id)).SingleOrDefault();
    public Announcement AddAnnouncement(Announcement a) => Query($"""
        INSERT INTO studio.announcements (title, body, tag, pinned, published_on)
        VALUES (@title, @body, @tag, @pinned, @date) RETURNING {AnnouncementColumns}
        """, ReadAnnouncement, ("title", a.Title), ("body", a.Text), ("tag", a.Tag), ("pinned", a.Pinned), ("date", a.Date)).Single();
    public void UpdateAnnouncement(Announcement a) => Update(
        "UPDATE studio.announcements SET title = @title, body = @body, tag = @tag, pinned = @pinned WHERE id = @id",
        ("title", a.Title), ("body", a.Text), ("tag", a.Tag), ("pinned", a.Pinned), ("id", a.Id));
    public void DeleteAnnouncement(int id) => Update("DELETE FROM studio.announcements WHERE id = @id", ("id", id));

    private const string DueColumns = "member_id, period, amount, is_paid, due_date, paid_at";
    private static MembershipDue ReadDue(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1),
        row.GetDecimal(2), row.GetBoolean(3),
        row.IsDBNull(4) ? null : row.GetFieldValue<DateOnly>(4),
        row.IsDBNull(5) ? null : row.GetFieldValue<DateOnly>(5));
    public MembershipDue? GetDue(int memberId, string period) => Query(
        $"SELECT {DueColumns} FROM studio.membership_dues WHERE member_id = @id AND period = @period",
        ReadDue, ("id", memberId), ("period", period)).SingleOrDefault();
    public IReadOnlyList<MembershipDue> GetDues(string period) => Query(
        $"SELECT {DueColumns} FROM studio.membership_dues WHERE period = @period", ReadDue, ("period", period));
    public IReadOnlyList<MembershipDue> GetMemberDues(int memberId) => Query(
        $"SELECT {DueColumns} FROM studio.membership_dues WHERE member_id = @id ORDER BY period DESC", ReadDue, ("id", memberId));
    public void SaveDue(MembershipDue due) => Update("""
        INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, due_date, paid_at)
        VALUES (@id, @period, @amount, @paid, @due, @paidAt)
        ON CONFLICT (member_id, period) DO UPDATE SET amount = EXCLUDED.amount, is_paid = EXCLUDED.is_paid,
            due_date = EXCLUDED.due_date, paid_at = EXCLUDED.paid_at
        """, ("id", due.MemberId), ("period", due.Period), ("amount", due.Amount), ("paid", due.IsPaid),
        ("due", (object?)due.DueDate ?? DBNull.Value), ("paidAt", (object?)due.PaidAt ?? DBNull.Value));
    public void DeleteDue(int memberId, string period) => Update(
        "DELETE FROM studio.membership_dues WHERE member_id = @id AND period = @period", ("id", memberId), ("period", period));

    // Toplamlar veritabanında tek sorguyla hesaplanır; satırlar API'ye taşınmaz.
    public CollectionTotals GetCollectionTotals(DateOnly from, DateOnly to) => Query("""
        SELECT COALESCE(SUM(amount) FILTER (WHERE is_paid AND paid_at BETWEEN @from AND @to), 0),
               (COUNT(*) FILTER (WHERE is_paid AND paid_at BETWEEN @from AND @to))::int,
               COALESCE(SUM(amount) FILTER (WHERE NOT is_paid AND due_date <= @to), 0),
               (COUNT(*) FILTER (WHERE NOT is_paid AND due_date <= @to))::int
        FROM studio.membership_dues
        """, row => new CollectionTotals(row.GetDecimal(0), row.GetInt32(1), row.GetDecimal(2), row.GetInt32(3)),
        ("from", from), ("to", to)).Single();

    public IReadOnlyList<Registration> GetRegistrations() => Query(
        "SELECT member_id, session_id, status FROM studio.session_registrations ORDER BY created_at, member_id",
        row => new Registration(row.GetInt32(0), row.GetInt32(1), row.GetString(2)));

    public Registration AddRegistration(int memberId, int sessionId, bool waitlistOnly = false)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        LockSession(connection, transaction, sessionId);
        if (waitlistOnly)
        {
            using var check = new NpgsqlCommand("""
                SELECT r.capacity - (SELECT COUNT(*) FROM studio.session_registrations x WHERE x.session_id = s.id AND x.status = 'Registered')
                FROM studio.sessions s JOIN studio.rooms r ON r.id = s.room_id WHERE s.id = @session
                """, connection, transaction);
            check.Parameters.AddWithValue("session", sessionId);
            if (Convert.ToInt64(check.ExecuteScalar()) > 0)
                throw new StudioManagement.Services.ConflictException("Bu oturumda boş yer var; bekleme listesine almaya gerek yok. Üyeyi Ders Kayıtları sayfasından kaydedin.");
        }
        using var insert = new NpgsqlCommand("""
            INSERT INTO studio.session_registrations (member_id, session_id, status)
            SELECT @member, s.id, CASE WHEN
                (SELECT COUNT(*) FROM studio.session_registrations x WHERE x.session_id = s.id AND x.status = 'Registered') < r.capacity
                THEN 'Registered' ELSE 'Waitlisted' END
            FROM studio.sessions s JOIN studio.rooms r ON r.id = s.room_id WHERE s.id = @session
            ON CONFLICT DO NOTHING RETURNING status
            """, connection, transaction);
        insert.Parameters.AddWithValue("member", memberId);
        insert.Parameters.AddWithValue("session", sessionId);
        var status = insert.ExecuteScalar() as string
            ?? throw new StudioManagement.Services.ConflictException("Bu üye bu oturuma zaten kayıtlı.");
        transaction.Commit();
        return new Registration(memberId, sessionId, status);
    }

    public void RemoveRegistration(int memberId, int sessionId)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        LockSession(connection, transaction, sessionId);
        using var delete = new NpgsqlCommand(
            "DELETE FROM studio.session_registrations WHERE member_id = @member AND session_id = @session RETURNING status",
            connection, transaction);
        delete.Parameters.AddWithValue("member", memberId);
        delete.Parameters.AddWithValue("session", sessionId);
        var status = delete.ExecuteScalar() as string ?? throw new KeyNotFoundException("Ders kaydı bulunamadı.");
        if (status == "Registered")
        {
            using var promote = new NpgsqlCommand("""
                UPDATE studio.session_registrations SET status = 'Registered'
                WHERE session_id = @session AND member_id = (
                    SELECT member_id FROM studio.session_registrations
                    WHERE session_id = @session AND status = 'Waitlisted' ORDER BY created_at, member_id LIMIT 1)
                """, connection, transaction);
            promote.Parameters.AddWithValue("session", sessionId);
            promote.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    // Aynı oturuma eşzamanlı kayıtlar sırayla işlenir; kontenjan aşılmaz.
    private static void LockSession(NpgsqlConnection connection, NpgsqlTransaction transaction, int sessionId)
    {
        using var command = new NpgsqlCommand("SELECT id FROM studio.sessions WHERE id = @id FOR UPDATE", connection, transaction);
        command.Parameters.AddWithValue("id", sessionId);
        if (command.ExecuteScalar() is null) throw new KeyNotFoundException("Oturum bulunamadı.");
    }

    private List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        using var reader = command.ExecuteReader();
        var results = new List<T>();
        while (reader.Read()) results.Add(map(reader));
        return results;
    }
    private void Update(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
    }
    private NpgsqlCommand CreateCommand(string sql, (string Name, object Value)[] parameters)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command;
    }
    private static Trainer ReadTrainer(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Member ReadMember(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Session ReadSession(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetFieldValue<DateOnly>(1),
        row.GetFieldValue<TimeOnly>(2), row.GetInt32(3), row.GetInt32(4), row.GetInt32(5));
}
