using ClosedXML.Excel;
using CollegeLMS.API.Data;
using CollegeLMS.API.Services;
using CollegeLMS.Tests.Fixtures;
using FluentAssertions;

namespace CollegeLMS.Tests.Unit.Services;

public class ScheduleImportRealFileTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly ScheduleImportService _sut;

    public ScheduleImportRealFileTests()
    {
        _db = TestDbContextFactory.Create();
        _sut = new ScheduleImportService(_db, new BellScheduleServiceStub());
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public void ParseScheduleMatrix_RealSchedule_ParsesWeeksWithTrailingDot()
    {
        var path = FindRepositoryFile(Path.Combine("import", "schedule", "Расписание.xlsx"));
        using var workbook = new XLWorkbook(path);

        var (entries, errors) = _sut.ParseScheduleMatrix(workbook);

        errors.Should().BeEmpty();

        var abaturov = entries.FirstOrDefault(e =>
            e.Subject?.Contains("ОБПиЗР") == true
            && e.TeacherName?.Contains("Абатуров") == true
            && e.Weeks.SequenceEqual(new[] { 3, 4 })
        );
        abaturov
            .Should()
            .NotBeNull("ячейка «224 ОБПиЗР (3,4.) Абатуров С.А.» должна сохранить неделю 4");

        var lab = entries.FirstOrDefault(e =>
            e.Subject?.Contains("ОПБД") == true
            && e.TeacherName?.Contains("Буценко") == true
            && e.Weeks.SequenceEqual(new[] { 12, 13 })
        );
        lab.Should()
            .NotBeNull("ячейка «203л ОПБД (12,13.) Буценко Е.В.» должна сохранить неделю 13");
    }

    [Fact]
    public void ParseScheduleMatrix_RealSchedule_ContainsMondayPeForIp245()
    {
        var path = FindRepositoryFile(Path.Combine("import", "schedule", "Расписание.xlsx"));
        using var workbook = new XLWorkbook(path);

        var (entries, errors) = _sut.ParseScheduleMatrix(workbook);

        errors.Should().BeEmpty();

        var pe = entries.SingleOrDefault(e =>
            e.GroupName == "ИП 245"
            && e.Day == "Monday"
            && e.Pair == 3
            && e.Subject == "Физкультура"
            && e.TeacherName == "Волков В.В."
        );
        pe.Should().NotBeNull("в шаблоне должна быть пара «с.з. Физкультура (12,14) Волков В.В.»");
        pe!.Weeks.Should().BeEquivalentTo(new[] { 12, 14 });
        pe.Room.Should().Be("с.з.");
    }

    [Fact]
    public void ParseScheduleMatrix_RealSchedule_ContainsThursdayPeForIs263AtWeek16()
    {
        var path = FindRepositoryFile(Path.Combine("import", "schedule", "Расписание.xlsx"));
        using var workbook = new XLWorkbook(path);

        var (entries, errors) = _sut.ParseScheduleMatrix(workbook);

        errors.Should().BeEmpty();

        var pe = entries.SingleOrDefault(e =>
            e.GroupName == "ИС 263-РЗ 263"
            && e.Day == "Thursday"
            && e.Pair == 1
            && e.Subject == "Физкультура"
            && e.TeacherName == "Кобзев М.В."
        );
        pe.Should().NotBeNull("в шаблоне должна быть пара «с.з. Физкультура (16) Кобзев М.В.»");
        pe!.Weeks.Should().BeEquivalentTo(new[] { 16 });
        pe.Room.Should().Be("с.з.");
    }

    private static string FindRepositoryFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Файл «{relativePath}» не найден в репозитории.");
    }
}
