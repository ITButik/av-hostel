using SQLite;
using av_hostel.Models;

namespace av_hostel.Services;

public class DatabaseService
{
    private SQLiteAsyncConnection? _db;

    public const int CurrentSchemaVersion = 1;

    private static readonly string DbPath =
        Path.Combine(FileSystem.AppDataDirectory, "avhostel.db3");

    public static string DbFilePath => DbPath;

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
        await _db.CreateTableAsync<SchemaInfo>();
        await _db.CreateTableAsync<AuditLog>();

        // Stamp schema version on first create
        if (await _db.Table<SchemaInfo>().CountAsync() == 0)
            await _db.InsertAsync(new SchemaInfo { Id = 1, Version = CurrentSchemaVersion });
    }

    private async Task SeedAsync()
    {
        // ── First-launch only: admin user, academic year, fee categories ──────

        if (await _db!.Table<User>().CountAsync() == 0)
        {
            await _db.InsertAsync(new User
            {
                Name = "Administrator",
                Email = "admin@avhostel.edu",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123", workFactor: 10),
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
                new FeeCategory { Name = "Tuition Fee",   IsMonthly = true,  IsHostelFee = false, DisplayOrder = 1 },
                new FeeCategory { Name = "Hostel Fee",    IsMonthly = true,  IsHostelFee = true,  DisplayOrder = 2 },
                new FeeCategory { Name = "Miscellaneous", IsMonthly = false, IsHostelFee = false, DisplayOrder = 3 },
            });
        }

        // ── Class grades + sections (runs whenever table is empty) ────────────

        if (await _db.Table<ClassGrade>().CountAsync() == 0)
        {
            var currentYear = await _db.Table<AcademicYear>()
                                       .Where(y => y.IsCurrent)
                                       .FirstOrDefaultAsync();
            if (currentYear != null)
            {
                string[] classNames =
                {
                    "Class I", "Class II", "Class III", "Class IV", "Class V",
                    "Class VI", "Class VII", "Class VIII", "Class IX", "Class X",
                    "Class XI", "Class XII"
                };

                var grades = classNames.Select((name, i) => new ClassGrade
                {
                    Name = name,
                    DisplayOrder = i + 1,
                    AcademicYearId = currentYear.Id
                }).ToList();

                await _db.InsertAllAsync(grades);

                // Reload to get assigned IDs
                grades = await _db.Table<ClassGrade>()
                                  .Where(g => g.AcademicYearId == currentYear.Id)
                                  .OrderBy(g => g.DisplayOrder)
                                  .ToListAsync();

                var sections = new List<Section>();
                foreach (var grade in grades)
                {
                    sections.Add(new Section { Name = "A", ClassGradeId = grade.Id });
                    sections.Add(new Section { Name = "B", ClassGradeId = grade.Id });
                    sections.Add(new Section { Name = "C", ClassGradeId = grade.Id });
                }
                await _db.InsertAllAsync(sections);
            }
        }

        // ── Hostel rooms (runs whenever table is empty) ───────────────────────

        if (await _db.Table<Room>().CountAsync() == 0)
        {
            // Single hostel block as the parent entity (required by schema)
            var hostelId = await _db.InsertAsync(new HostelBlock
            {
                Name = "Hostel", Type = HostelType.Mixed, IsActive = true
            });
            var hostel = await _db.Table<HostelBlock>().FirstOrDefaultAsync();

            if (hostel != null)
            {
                var rooms = new List<Room>();
                // 3 floors, 6 rooms each — room numbers carry floor prefix (101, 102 … 306)
                for (int floor = 1; floor <= 3; floor++)
                {
                    for (int r = 1; r <= 6; r++)
                    {
                        rooms.Add(new Room
                        {
                            RoomNumber = $"{floor}{r:D2}",
                            BlockId = hostel.Id,
                            Capacity = 4,
                            Floor = floor,
                            RoomType = RoomTypes.Sharing,
                            IsActive = true
                        });
                    }
                }
                await _db.InsertAllAsync(rooms);
            }
        }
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

    public async Task<FeeStructure?> GetFeeStructureAsync(int id) =>
        await Db.Table<FeeStructure>().Where(s => s.Id == id).FirstOrDefaultAsync();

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

    // ── Fee dashboard stats ───────────────────────────────────────────────────

    public async Task<decimal> GetTodayCollectionAsync(int yearId)
    {
        var today = DateTime.Today;
        var list = await Db.Table<FeeTransaction>()
                            .Where(t => t.AcademicYearId == yearId && t.PaidDate != null)
                            .ToListAsync();
        return list.Where(t => t.PaidDate!.Value.Date == today).Sum(t => t.PaidAmount);
    }

    public async Task<decimal> GetMonthCollectionAsync(int yearId)
    {
        var now = DateTime.Now;
        var list = await Db.Table<FeeTransaction>()
                            .Where(t => t.AcademicYearId == yearId && t.PaidDate != null)
                            .ToListAsync();
        return list.Where(t => t.PaidDate!.Value.Year == now.Year && t.PaidDate.Value.Month == now.Month)
                   .Sum(t => t.PaidAmount);
    }

    public async Task<decimal> GetTotalPendingFeeAsync(int yearId)
    {
        var list = await Db.Table<FeeTransaction>()
                            .Where(t => t.AcademicYearId == yearId)
                            .ToListAsync();
        return list.Where(t => t.Status == FeeStatus.Pending ||
                               t.Status == FeeStatus.Partial  ||
                               t.Status == FeeStatus.Overdue)
                   .Sum(t => t.Amount - t.PaidAmount);
    }

    public async Task<int> GetDefaulterCountAsync(int yearId)
    {
        var list = await Db.Table<FeeTransaction>()
                            .Where(t => t.AcademicYearId == yearId && t.Status == FeeStatus.Overdue)
                            .ToListAsync();
        return list.Select(t => t.StudentId).Distinct().Count();
    }

    public async Task<bool> HasPaidTransactionsForCategoryAsync(int categoryId, int yearId) =>
        await Db.Table<FeeTransaction>()
                .Where(t => t.FeeCategoryId == categoryId &&
                            t.AcademicYearId == yearId &&
                            (t.Status == FeeStatus.Paid || t.Status == FeeStatus.Partial))
                .CountAsync() > 0;

    // ── Receipt counter ───────────────────────────────────────────────────────

    public string GenerateReceiptNumber(string yearName)
    {
        // "2025-26" → "2526"
        var parts = yearName.Split('-');
        var ay = parts.Length == 2
            ? parts[0][^2..] + parts[1].PadLeft(2, '0')
            : yearName.Replace("-", "");
        var key = $"receipt_counter_{ay}";
        var seq = Preferences.Default.Get(key, 0) + 1;
        Preferences.Default.Set(key, seq);
        return $"RCP-{ay}-{seq:D4}";
    }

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

    public async Task<List<int>> GetAvailableFloorsAsync()
    {
        var rooms = await Db.Table<Room>().Where(r => r.IsActive).ToListAsync();
        return rooms.Select(r => r.Floor).Distinct().OrderBy(f => f).ToList();
    }

    public Task<List<Room>> GetRoomsByFloorAsync(int floor) =>
        Db.Table<Room>().Where(r => r.IsActive && r.Floor == floor).OrderBy(r => r.RoomNumber).ToListAsync();

    public async Task<Room?> GetRoomAsync(int id) =>
        await Db.Table<Room>().Where(r => r.Id == id).FirstOrDefaultAsync();

    /// <summary>All rooms (including inactive), ordered by floor then room number.</summary>
    public Task<List<Room>> GetAllRoomsAsync() =>
        Db.Table<Room>().OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber).ToListAsync();

    public async Task<HostelBlock> GetOrCreateDefaultBlockAsync()
    {
        var block = await Db.Table<HostelBlock>().FirstOrDefaultAsync();
        if (block != null) return block;
        var newBlock = new HostelBlock { Name = "Hostel", Type = HostelType.Mixed, IsActive = true };
        await Db.InsertAsync(newBlock);
        return newBlock;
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

    public async Task<HostelAllotment?> GetAllotmentAsync(int id) =>
        await Db.Table<HostelAllotment>().Where(a => a.Id == id).FirstOrDefaultAsync();

    public async Task<bool> IsBedOccupiedAsync(int roomId, string? bedNumber, int? excludeAllotmentId = null)
    {
        if (string.IsNullOrWhiteSpace(bedNumber)) return false;
        var list = await Db.Table<HostelAllotment>()
                            .Where(a => a.RoomId == roomId && a.IsActive)
                            .ToListAsync();
        if (excludeAllotmentId.HasValue)
            list = list.Where(a => a.Id != excludeAllotmentId.Value).ToList();
        return list.Any(a => a.BedNumber == bedNumber.Trim());
    }

    public Task<int> SaveHostelAllotmentAsync(HostelAllotment allotment) =>
        allotment.Id == 0 ? Db.InsertAsync(allotment) : Db.UpdateAsync(allotment);

    public Task<int> DeleteHostelAllotmentAsync(HostelAllotment allotment) =>
        Db.DeleteAsync(allotment);

    // ── Pending stats (per-student fee rate calculation) ──────────────────────
    // Correctly counts pending even for students who have never paid anything.

    public async Task<(decimal TotalPending, int DefaulterCount)> GetPendingStatsAsync(int yearId)
    {
        var year = await Db.Table<AcademicYear>().Where(y => y.Id == yearId).FirstOrDefaultAsync();
        if (year == null) return (0, 0);

        var students   = await Db.Table<Student>().Where(s => s.AcademicYearId == yearId && s.IsActive).ToListAsync();
        var categories = await Db.Table<FeeCategory>().Where(c => c.IsActive).ToListAsync();
        var structures = await Db.Table<FeeStructure>().Where(s => s.AcademicYearId == yearId && s.IsActive).ToListAsync();
        var txnMap     = (await Db.Table<FeeTransaction>().Where(t => t.AcademicYearId == yearId).ToListAsync())
                            .GroupBy(t => t.StudentId)
                            .ToDictionary(g => g.Key, g => g.ToList());

        var now = DateTime.Now < year.EndDate ? DateTime.Now : year.EndDate;

        decimal totalPending  = 0;
        int     defaulterCount = 0;

        foreach (var stu in students)
        {
            txnMap.TryGetValue(stu.Id, out var stuTxns);
            stuTxns ??= new List<FeeTransaction>();

            var effStart = stu.AdmissionDate > year.StartDate ? stu.AdmissionDate : year.StartDate;
            int months = Math.Max(1, Math.Min(
                (now.Year  - effStart.Year)  * 12 +
                (now.Month - effStart.Month) + 1, 12));

            decimal stuPending = 0;
            foreach (var cat in categories)
            {
                if (cat.IsHostelFee && !stu.IsHostelResident) continue;

                decimal due;
                if (cat.IsMonthly)
                {
                    var rate = cat.IsHostelFee ? stu.MonthlyHostelFee : stu.MonthlyTuitionFee;
                    if (rate <= 0) continue;
                    due = rate * months;
                }
                else
                {
                    var str = structures.FirstOrDefault(s =>
                        s.FeeCategoryId == cat.Id &&
                        (s.ClassGradeId == stu.ClassGradeId || s.ClassGradeId == null));
                    if (str == null) continue;
                    due = str.Amount;
                }

                decimal paid    = stuTxns.Where(t => t.FeeCategoryId == cat.Id).Sum(t => t.PaidAmount);
                decimal pending = Math.Max(0, due - paid);
                stuPending += pending;
            }

            if (stuPending > 0)
            {
                totalPending += stuPending;
                defaulterCount++;
            }
        }

        return (totalPending, defaulterCount);
    }

    // ── Reports helpers ───────────────────────────────────────────────────────

    public async Task<List<Section>> GetAllSectionsForYearAsync(int yearId)
    {
        var grades   = await GetClassGradesAsync(yearId);
        var gradeIds = grades.Select(g => g.Id).ToHashSet();
        var all      = await Db.Table<Section>().ToListAsync();
        return all.Where(s => gradeIds.Contains(s.ClassGradeId))
                  .OrderBy(s => s.Name)
                  .ToList();
    }

    // ── Dashboard stats ───────────────────────────────────────────────────────

    public Task<int> GetHostellerCountAsync(int yearId) =>
        Db.Table<Student>()
          .Where(s => s.AcademicYearId == yearId && s.IsActive && s.IsHostelResident)
          .CountAsync();

    public Task<int> GetDayScholarCountAsync(int yearId) =>
        Db.Table<Student>()
          .Where(s => s.AcademicYearId == yearId && s.IsActive && !s.IsHostelResident)
          .CountAsync();

    public async Task<int> GetNewAdmissionsThisMonthAsync(int yearId)
    {
        var now = DateTime.Now;
        var list = await Db.Table<Student>()
                            .Where(s => s.AcademicYearId == yearId && s.IsActive)
                            .ToListAsync();
        return list.Count(s => s.AdmissionDate.Year == now.Year && s.AdmissionDate.Month == now.Month);
    }

    public Task<int> GetTotalRoomCountAsync() =>
        Db.Table<Room>().Where(r => r.IsActive).CountAsync();

    public async Task<int> GetTotalBedCapacityAsync()
    {
        var rooms = await Db.Table<Room>().Where(r => r.IsActive).ToListAsync();
        return rooms.Sum(r => r.Capacity);
    }

    public Task<int> GetOccupiedBedsTotalAsync() =>
        Db.Table<HostelAllotment>().Where(a => a.IsActive).CountAsync();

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

    // ── Backup & Restore ──────────────────────────────────────────────────────

    public async Task CloseAndResetAsync()
    {
        if (_db is null) return;
        await _db.CloseAsync();
        _db = null;
    }

    public Task WriteAuditLogAsync(string action, string? details = null) =>
        Db.InsertAsync(new AuditLog { Action = action, Details = details, Timestamp = DateTime.Now });

    public async Task<List<AuditLog>> GetRecentAuditLogsAsync(int limit = 8)
    {
        var list = await Db.Table<AuditLog>()
                            .OrderByDescending(a => a.Timestamp)
                            .ToListAsync();
        return list.Take(limit).ToList();
    }

    public static Task<long> GetDbFileSizeAsync()
    {
        try { return Task.FromResult(new FileInfo(DbFilePath).Length); }
        catch { return Task.FromResult(0L); }
    }

    // Validates a candidate .db file for import.
    // Returns (true, "") on success or (false, errorMessage) on failure.
    public async Task<(bool Success, string Error)> ValidateImportAsync(string filePath)
    {
        SQLiteAsyncConnection? tempDb = null;
        try
        {
            // ReadOnly only — no SharedCache (SharedCache + ReadOnly can be unreliable on Android)
            tempDb = new SQLiteAsyncConnection(filePath, SQLiteOpenFlags.ReadOnly);

            // Check schema version table exists and version matches
            SchemaInfo? info;
            try
            {
                info = await tempDb.Table<SchemaInfo>().FirstOrDefaultAsync();
            }
            catch
            {
                return (false, "Not a valid AV Hostel backup file (schema version info not found).");
            }

            if (info == null)
                return (false, "Not a valid AV Hostel backup file (schema version record missing).");

            if (info.Version != CurrentSchemaVersion)
                return (false,
                    $"Schema version mismatch: backup is v{info.Version}, app requires v{CurrentSchemaVersion}.");

            // Verify required tables are present — names must match [Table("...")] attributes in models
            foreach (var table in new[]
                { "Students", "Users", "AcademicYears", "Rooms", "FeeCategories",
                  "FeeStructures", "FeeTransactions", "HostelAllotments" })
            {
                try
                {
                    await tempDb.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [{table}] LIMIT 1");
                }
                catch
                {
                    return (false, $"Invalid backup: required table '{table}' not found.");
                }
            }

            return (true, string.Empty);
        }
        catch (SQLiteException)
        {
            return (false, "File is not a valid SQLite database. It may be corrupted or in the wrong format.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not read backup file: {ex.Message}");
        }
        finally
        {
            if (tempDb is not null)
                await tempDb.CloseAsync();
        }
    }
}
