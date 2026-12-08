using Microsoft.EntityFrameworkCore;
using FitEdu.TestSupport;
using FitEdu.Infrastructure.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Extensions;
using FitEdu.Domain.Identity;
using Shouldly;
using Xunit;

namespace FitEdu.Domain.Tests;

/// <summary>
/// <see cref="AssessmentSubmissionSearchExtensions.ApplySort"/> run as EF queries
/// against the InMemory provider, plus a ToQueryString guard for SQL Server
/// translatability. Submissions get fixed ascending Ids so ThenBy(Id) tie-breaks
/// are deterministic.
/// </summary>
public class AssessmentSubmissionSearchExtensionsTests
{
    private static Guid FixedId(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");

    private static ApplicationUser User(string id, string first, string last) => new()
    {
        Id = id,
        Email = $"{id}@x.com",
        UserName = $"{id}@x.com",
        FirstName = first,
        LastName = last
    };

    private static AssessmentSubmission Submission(
        int id, ApplicationUser user, AssessmentDefinition definition, int submittedYear) =>
        new()
        {
            Id = FixedId(id),
            UserId = user.Id,
            User = user,
            AssessmentDefinitionId = definition.Id,
            AssessmentDefinition = definition,
            AnswersJson = "{}",
            SubmittedAt = new DateTimeOffset(submittedYear, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };

    private static AssessmentDefinition Definition(string title, string? categoryName = null) => new()
    {
        Id = Guid.NewGuid(),
        TitleEn = title,
        Key = title.ToLowerInvariant(),
        SchemaJson = "{}",
        Category = categoryName is null ? null : new Category { Id = Guid.NewGuid(), NameEn = categoryName }
    };

    // Seed (Ids ascending A<B<C):
    //   A: user Zoe Adams  (a@x),  def "Mindset"  cat "Zeta",  2020
    //   B: user Ann Brown  (b@x),  def "Cardio"   cat "Echo",  2022
    //   C: user Ann Adams  (c@x),  def "Skills"   no category, 2021
    private static async Task<ApplicationDbContext> SeedAsync()
    {
        var db = DbContextFactory.CreateInMemory();
        var zoe = User("a-user", "Zoe", "Adams");
        var annB = User("b-user", "Ann", "Brown");
        var annA = User("c-user", "Ann", "Adams");
        db.AssessmentSubmissions.AddRange(
            Submission(1, zoe, Definition("Mindset", "Zeta"), 2020),
            Submission(2, annB, Definition("Cardio", "Echo"), 2022),
            Submission(3, annA, Definition("Skills"), 2021));
        await db.SaveChangesAsync();
        return db;
    }

    [Theory]
    [InlineData("user", "asc", "3,2,1")]  // shown name (no display name: first then last): Ann Adams, Ann Brown, Zoe Adams
    [InlineData("user", "desc", "1,2,3")]
    [InlineData("email", "asc", "1,2,3")]
    [InlineData("email", "desc", "3,2,1")]
    [InlineData("title", "asc", "2,1,3")]
    [InlineData("title", "desc", "3,1,2")]
    [InlineData("category", "asc", "3,2,1")] // null category first
    [InlineData("category", "desc", "1,2,3")]
    [InlineData("submittedat", "asc", "1,3,2")]
    [InlineData("submittedat", "desc", "2,3,1")]
    [InlineData(null, null, "2,3,1")]        // default = submittedat desc (pre-sorting behavior)
    [InlineData("unknown", "asc", "2,3,1")]
    public async Task ApplySort_OrdersAsExpected(string? sortBy, string? sortDir, string expectedCsv)
    {
        await using var db = await SeedAsync();

        var ids = await db.AssessmentSubmissions
            .ApplySort(sortBy, sortDir)
            .Select(s => s.Id)
            .ToListAsync();

        string.Join(",", ids.Select(id => id.ToString("N").TrimStart('0'))).ShouldBe(expectedCsv);
    }

    [Theory]
    [InlineData("asc", "2,3,1")]  // shown names: "Ann Brown", "Bob", "Mia"
    [InlineData("desc", "1,3,2")]
    public async Task ApplySort_User_OrdersByTheDisplayNameElseFirstAndLastName(string sortDir, string expectedCsv)
    {
        // P07-16: the admin page shows DisplayName, else "First Last"; the old sort by LastName put "Bob" (Adams) first.
        await using var db = DbContextFactory.CreateInMemory();
        var mia = User("a-user", "Zoe", "Adams");
        mia.DisplayName = "Mia";
        var annBrown = User("b-user", "Ann", "Brown");
        var bob = User("c-user", "Cid", "Adams");
        bob.DisplayName = "Bob";
        var definition = Definition("Mindset");
        db.AssessmentSubmissions.AddRange(
            Submission(1, mia, definition, 2020), Submission(2, annBrown, definition, 2021), Submission(3, bob, definition, 2022));
        await db.SaveChangesAsync();

        var ids = await db.AssessmentSubmissions.ApplySort("user", sortDir).Select(s => s.Id).ToListAsync();

        string.Join(",", ids.Select(id => id.ToString("N").TrimStart('0'))).ShouldBe(expectedCsv);
    }

    [Theory]
    [InlineData("asc", "2,1,3")]  // "Cardio" (no Greek title, English fallback; Latin before Greek), "Άλφα" (Mindset), "Βήτα" (Skills)
    [InlineData("desc", "3,1,2")]
    public async Task ApplySort_TitleForGreek_OrdersByTheGreekTitleWithEnglishFallback(string sortDir, string expectedCsv)
    {
        await using var db = await SeedAsync();
        var definitions = await db.AssessmentDefinitions.ToListAsync();
        definitions.Single(d => d.TitleEn == "Mindset").TitleEl = "Άλφα";
        definitions.Single(d => d.TitleEn == "Skills").TitleEl = "Βήτα";
        await db.SaveChangesAsync();

        var ids = await db.AssessmentSubmissions
            .ApplySort("title", sortDir, isEl: true)
            .Select(s => s.Id)
            .ToListAsync();

        string.Join(",", ids.Select(id => id.ToString("N").TrimStart('0'))).ShouldBe(expectedCsv);
    }

    [Theory]
    [InlineData("asc", "3,1,2")]  // no category first, then "Άλφα" (Zeta), "Βήτα" (Echo)
    [InlineData("desc", "2,1,3")]
    public async Task ApplySort_CategoryForGreek_OrdersByTheGreekNameWithEnglishFallback(string sortDir, string expectedCsv)
    {
        await using var db = await SeedAsync();
        var categories = await db.Categories.ToListAsync();
        categories.Single(c => c.NameEn == "Zeta").NameEl = "Άλφα";
        categories.Single(c => c.NameEn == "Echo").NameEl = "Βήτα";
        await db.SaveChangesAsync();

        var ids = await db.AssessmentSubmissions
            .ApplySort("category", sortDir, isEl: true)
            .Select(s => s.Id)
            .ToListAsync();

        string.Join(",", ids.Select(id => id.ToString("N").TrimStart('0'))).ShouldBe(expectedCsv);
    }

    [Fact]
    public void ApplySort_CategoryForGreek_TranslatesToSqlServerSql()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=unused;Database=unused;")
            .Options;
        using var db = new ApplicationDbContext(options);

        db.AssessmentSubmissions.ApplySort("category", "asc", isEl: true).ToQueryString().ShouldContain("NameEl");
    }

    [Fact]
    public void ApplySort_TitleForGreek_TranslatesToSqlServerSql()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=unused;Database=unused;")
            .Options;
        using var db = new ApplicationDbContext(options);

        db.AssessmentSubmissions.ApplySort("title", "asc", isEl: true).ToQueryString().ShouldContain("TitleEl");
    }

    [Theory]
    [InlineData("user")]
    [InlineData("email")]
    [InlineData("title")]
    [InlineData("category")]
    [InlineData("submittedat")]
    public void ApplySort_EveryKey_TranslatesToSqlServerSql(string sortBy)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=unused;Database=unused;")
            .Options;
        using var db = new ApplicationDbContext(options);

        db.AssessmentSubmissions.ApplySort(sortBy, "desc").ToQueryString().ShouldContain("ORDER BY");
    }
}
