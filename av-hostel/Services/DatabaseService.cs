using SQLite;
using av_hostel.Models;

namespace av_hostel.Services;

public class DatabaseService
{
    private SQLiteAsyncConnection? _db;

    private static readonly string DbPath =
        Path.Combine(FileSystem.AppDataDirectory, "avhostel.db3");

    // ── Initialisation ────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        if (_db is not null) return;

        _db = new SQLiteAsyncConnection(
            DbPath,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

        await CreateTablesAsync();
        await SeedAsync();
    }

    private async Task CreateTablesAsync()
    {
        await _db!.CreateTableAsync<School>();
        await _db.CreateTableAsync<AcademicYear>();
        await _db.CreateTableAsync<ClassGrade>();
        await _db.CreateTableAsync<Section>();
        await _db.CreateTableAsync<Student>();
        await _db.CreateTableAsync<FeeCategory>();
        await _db.CreateTableAsync<FeeStructure>();
        await _db.CreateTableAsync<FeeTransaction>();
        await _db.CreateTableAsync<HostelBlock>();
        await _db.CreateTableAsync<Room>();
        await _db.CreateTableAsync<HostelAllotment>();
        await _db.CreateTableAsync<User>();
    }

    private async Task SeedAsync()
    {
        // Run only on first launch (no users yet)
        if (await _db!.Table<User>().CountAsync() > 0) return;

        await _db.InsertAsync(new User
        {
            Name = "Administrator",
            Email = "admin@avhostel.edu",
            PasswordHash = "changeme", // replace with BCrypt hash before production
            Role = UserRole.Admin,
            IsActive = true
        });

        var now = DateTime.Now;
        var yearStart = now.Month >= 4
            ? new DateTime(now.Year, 4, 1)
            : new DateTime(now.Year - 1, 4, 1);
        var yearLabel = $"{yearStart.Year}-{(yearStart.Year + 1) % 100:00}";

        await _db.InsertAsync(new AcademicYear
        {
            Name = yearLabel,
            StartDate = yearStart,
            EndDate = yearStart.AddYears(1).AddDays(-1),
            IsCurrent = true
        });

        await _db.InsertAllAsync(new[]
        {
            new FeeCategory { Name = "Tuition Fee",    IsMonthly = true,  DisplayOrder = 1 },
            new FeeCategory { Name = "Hostel Fee",     IsMonthly = true,  IsHostelFee = true, DisplayOrder = 2 },
            new FeeCategory { Name = "Exam Fee",       IsMonthly = false, DisplayOrder = 3 },
            new FeeCategory { Name = "Transport Fee",  IsMonthly = true,  DisplayOrder = 4 },
            new FeeCategory { Name = "Annual Charges", IsMonthly = false, DisplayOrder = 5 },
        });
    }

    private SQLiteAsyncConnection Db =>
        _db ?? throw new InvalidOperationException("Call InitializeAsync() before using DatabaseService.");

    // ── Schools ───────────────────────────────────────────────────────────────

    public async Task<School?> GetSchoolAsync() =>
        await Db.Table<School>().FirstOrDefaultAsync();

    public async Task<int> SaveSchoolAsync(School school)
    {
        school.UpdatedAt = DateTime.Now;
        return school.Id == 0 ? await Db.InsertAsync(school) : await Db.UpdateAsync(school);
    }

    // ── Academic Years ────────────────────────────────────────────────────────

    public Task<List<AcademicYear>> GetAcademicYearsAsync() =>
        Db.Table<AcademicYear>().OrderByDescending(y => y.StartDate).ToListAsync();

    public async Task<AcademicYear?> GetCurrentAcademicYearAsync() =>
        await Db.Table<AcademicYear>().Where(y => y.IsCurrent).FirstOrDefaultAsync();

    public Task<int> SaveAcademicYearAsync(AcademicYear year) =>
        year.Id == 0 ? Db.InsertAsync(year) : Db.UpdateAsync(year);

    // ── Class Grades ──────────────────────────────────────────────────────────

    public Task<List<ClassGrade>> GetClassGradesAsync(int academicYearId) =>
        Db.Table<ClassGrade>()
          .Where(c => c.AcademicYearId == academicYearId)
          .OrderBy(c => c.DisplayOrder)
          .ToListAsync();

    public Task<int> SaveClassGradeAsync(ClassGrade grade) =>
        grade.Id == 0 ? Db.InsertAsync(grade) : Db.UpdateAsync(grade);

    public Task<int> DeleteClassGradeAsync(ClassGrade grade) =>
        Db.DeleteAsync(grade);

    // ── Sections ──────────────────────────────────────────────────────────────

    public Task<List<Section>> GetSectionsAsync(int classGradeId) =>
        Db.Table<Section>().Where(s => s.ClassGradeId == classGradeId).ToListAsync();

    public Task<int> SaveSectionAsync(Section section) =>
        section.Id == 0 ? Db.InsertAsync(section) : Db.UpdateAsync(section);

    public Task<int> DeleteSectionAsync(Section section) =>
        Db.DeleteAsync(section);

    // ── Students ──────────────────────────────────────────────────────────────

    public async Task<List<Student>> GetStudentsAsync(
        int? academicYearId = null,
        bool? isActive = null,
        bool? isHostelResident = null)
    {
        var list = await Db.Table<Student>().ToListAsync();

        if (academicYearId.HasValue)
            list = list.Where(s => s.AcademicYearId == academicYearId.Value).ToList();
        if (isActive.HasValue)
            list = list.Where(s => s.IsActive == isActive.Value).ToList();
        if (isHostelResident.HasValue)
            list = list.Where(s => s.IsHostelResident == isHostelResident.Value).ToList();

        return list.OrderBy(s => s.FirstName).ThenBy(s => s.LastName).ToList();
    }

    public async Task<Student?> GetStudentAsync(int id) =>
        await Db.Table<Student>().Where(s => s.Id == id).FirstOrDefaultAsync();

    public async Task<Student?> GetStudentByAdmissionNumberAsync(string number) =>
        await Db.Table<Student>().Where(s => s.AdmissionNumber == number).FirstOrDefaultAsync();

    public async Task<int> SaveStudentAsync(Student student)
    {
        student.UpdatedAt = DateTime.Now;
        return student.Id == 0 ? await Db.InsertAsync(student) : await Db.UpdateAsync(student);
    }

    public Task<int> DeleteStudentAsync(Student student) =>
        Db.DeleteAsync(student);

    public Task<int> GetStudentCountAsync(int academicYearId) =>
        Db.Table<Student>().Where(s => s.AcademicYearId == academicYearId && s.IsActive).CountAsync();

    // ── Fee Categories ────────────────────────────────────────────────────────

    public Task<List<FeeCategory>> GetFeeCategoriesAsync(bool activeOnly = true) =>
        activeOnly
            ? Db.Table<FeeCategory>().Where(f => f.IsActive).OrderBy(f => f.DisplayOrder).ToListAsync()
            : Db.Table<FeeCategory>().OrderBy(f => f.DisplayOrder).ToListAsync();

    public Task<int> SaveFeeCategoryAsync(FeeCategory category) =>
        category.Id == 0 ? Db.InsertAsync(category) : Db.UpdateAsync(category);

    // ── Fee Structures ────────────────────────────────────────────────────────

    public async Task<List<FeeStructure>> GetFeeStructuresAsync(int academicYearId, int? classGradeId = null)
    {
        var list = await Db.Table<FeeStructure>()
                            .Where(f => f.AcademicYearId == academicYearId)
                            .ToListAsync();

        if (classGradeId.HasValue)
            list = list.Where(f => f.ClassGradeId == classGradeId.Value || f.ClassGradeId == null).ToList();

        return list;
    }

    public async Task<int> SaveFeeStructureAsync(FeeStructure structure)
    {
        structure.UpdatedAt = DateTime.Now;
        return structure.Id == 0 ? await Db.InsertAsync(structure) : await Db.UpdateAsync(structure);
    }

    public Task<int> DeleteFeeStructureAsync(FeeStructure structure) =>
        Db.DeleteAsync(structure);

    // ── Fee Transactions ──────────────────────────────────────────────────────

    public async Task<List<FeeTransaction>> GetFeeTransactionsAsync(
        int? studentId = null,
        string? status = null,
        int? academicYearId = null,
        int? month = null,
        int? year = null)
    {
        var list = await Db.Table<FeeTransaction>().ToListAsync();

        if (studentId.HasValue)    list = list.Where(f => f.StudentId == studentId.Value).ToList();
        if (status is not null)    list = list.Where(f => f.Status == status).ToList();
        if (academicYearId.HasValue) list = list.Where(f => f.AcademicYearId == academicYearId.Value).ToList();
        if (month.HasValue)        list = list.Where(f => f.Month == month.Value).ToList();
        if (year.HasValue)         list = list.Where(f => f.Year == year.Value).ToList();

        return list.OrderByDescending(f => f.DueDate).ToList();
    }

    public async Task<FeeTransaction?> GetFeeTransactionAsync(int id) =>
        await Db.Table<FeeTransaction>().Where(f => f.Id == id).FirstOrDefaultAsync();

    public async Task<FeeTransaction?> GetFeeTransactionByReceiptAsync(string receiptNumber) =>
        await Db.Table<FeeTransaction>().Where(f => f.ReceiptNumber == receiptNumber).FirstOrDefaultAsync();

    public async Task<int> SaveFeeTransactionAsync(FeeTransaction tx)
    {
        tx.UpdatedAt = DateTime.Now;
        return tx.Id == 0 ? await Db.InsertAsync(tx) : await Db.UpdateAsync(tx);
    }

    public Task<int> DeleteFeeTransactionAsync(FeeTransaction tx) =>
        Db.DeleteAsync(tx);

    /// <summary>Total paid amount for an academic year.</summary>
    public async Task<decimal> GetTotalCollectedAsync(int academicYearId)
    {
        var paid = await Db.Table<FeeTransaction>()
                            .Where(f => f.AcademicYearId == academicYearId && f.Status == FeeStatus.Paid)
                            .ToListAsync();
        return paid.Sum(f => f.PaidAmount);
    }

    /// <summary>Count of pending / overdue transactions.</summary>
    public Task<int> GetPendingFeeCountAsync(int academicYearId) =>
        Db.Table<FeeTransaction>()
          .Where(f => f.AcademicYearId == academicYearId &&
                      (f.Status == FeeStatus.Pending || f.Status == FeeStatus.Overdue))
          .CountAsync();

    // ── Hostel Blocks ─────────────────────────────────────────────────────────

    public Task<List<HostelBlock>> GetHostelBlocksAsync() =>
        Db.Table<HostelBlock>().Where(b => b.IsActive).ToListAsync();

    public Task<int> SaveHostelBlockAsync(HostelBlock block) =>
        block.Id == 0 ? Db.InsertAsync(block) : Db.UpdateAsync(block);

    public Task<int> DeleteHostelBlockAsync(HostelBlock block) =>
        Db.DeleteAsync(block);

    // ── Rooms ─────────────────────────────────────────────────────────────────

    public async Task<List<Room>> GetRoomsAsync(int? blockId = null)
    {
        var query = Db.Table<Room>().Where(r => r.IsActive);
        var list = await (blockId.HasValue
            ? Db.Table<Room>().Where(r => r.IsActive && r.BlockId == blockId.Value)
            : Db.Table<Room>().Where(r => r.IsActive))
            .OrderBy(r => r.RoomNumber)
            .ToListAsync();
        return list;
    }

    public Task<int> SaveRoomAsync(Room room) =>
        room.Id == 0 ? Db.InsertAsync(room) : Db.UpdateAsync(room);

    public Task<int> DeleteRoomAsync(Room room) =>
        Db.DeleteAsync(room);

    // ── Hostel Allotments ─────────────────────────────────────────────────────

    public async Task<List<HostelAllotment>> GetHostelAllotmentsAsync(
        int? academicYearId = null,
        int? roomId = null,
        bool activeOnly = true)
    {
        var list = await Db.Table<HostelAllotment>().ToListAsync();

        if (activeOnly)            list = list.Where(a => a.IsActive).ToList();
        if (academicYearId.HasValue) list = list.Where(a => a.AcademicYearId == academicYearId.Value).ToList();
        if (roomId.HasValue)       list = list.Where(a => a.RoomId == roomId.Value).ToList();

        return list;
    }

    public async Task<HostelAllotment?> GetActiveAllotmentForStudentAsync(int studentId) =>
        await Db.Table<HostelAllotment>()
                .Where(a => a.StudentId == studentId && a.IsActive)
                .FirstOrDefaultAsync();

    public Task<int> GetOccupiedBedCountAsync(int roomId) =>
        Db.Table<HostelAllotment>()
          .Where(a => a.RoomId == roomId && a.IsActive)
          .CountAsync();

    public Task<int> SaveHostelAllotmentAsync(HostelAllotment allotment) =>
        allotment.Id == 0 ? Db.InsertAsync(allotment) : Db.UpdateAsync(allotment);

    public Task<int> DeleteHostelAllotmentAsync(HostelAllotment allotment) =>
        Db.DeleteAsync(allotment);

    // ── Users ─────────────────────────────────────────────────────────────────

    public Task<List<User>> GetUsersAsync() =>
        Db.Table<User>().OrderBy(u => u.Name).ToListAsync();

    public async Task<User?> GetUserAsync(int id) =>
        await Db.Table<User>().Where(u => u.Id == id).FirstOrDefaultAsync();

    public async Task<User?> GetUserByEmailAsync(string email) =>
        await Db.Table<User>().Where(u => u.Email == email).FirstOrDefaultAsync();

    public async Task<int> SaveUserAsync(User user)
    {
        user.UpdatedAt = DateTime.Now;
        return user.Id == 0 ? await Db.InsertAsync(user) : await Db.UpdateAsync(user);
    }

    public Task<int> DeleteUserAsync(User user) =>
        Db.DeleteAsync(user);
}
