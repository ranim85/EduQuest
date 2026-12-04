using EduQuest.Application.Abstractions;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.Persistence;

/// <summary>Creates/migrates the database at startup and optionally seeds demo data for every role.</summary>
public static class DatabaseInitializer
{
    public const string DemoEmail = "demo@eduquest.local";
    public const string DemoPassword = "Demo1234!";
    public const string TeacherEmail = "prof@eduquest.local";
    public const string TeacherPassword = "Prof1234!";
    public const string AdminEmail = "admin@eduquest.local";
    public const string AdminPassword = "Admin1234!";

    public static async Task InitializeAsync(IServiceProvider services, bool seedDemoData, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        // Migrations when the project has some for this provider (scripts/add-migration.sh), otherwise create the schema.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync(ct);
        else
            await db.Database.EnsureCreatedAsync(ct);

        if (seedDemoData && !await db.Accounts.AnyAsync(ct))
        {
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var now = DateTime.UtcNow;
            SeedDemoFamily(db, hasher, now);
            SeedTeacher(db, hasher, now);
            SeedAdminAndQuestionBank(db, hasher, now);
            await db.SaveChangesAsync(ct);
            logger.LogInformation(
                "Demo data seeded. Parent {Parent} / {ParentPwd}, teacher {Teacher} / {TeacherPwd}, admin {Admin} / {AdminPwd}",
                DemoEmail, DemoPassword, TeacherEmail, TeacherPassword, AdminEmail, AdminPassword);
        }
    }

    private static void SeedDemoFamily(EduQuestDbContext db, IPasswordHasher hasher, DateTime now)
    {
        var parent = Account.Create(DemoEmail, "Famille Démo", hasher.Hash(DemoPassword), now);
        db.Accounts.Add(parent);

        // A 6-year-old who has just started.
        var lina = Player.Create(parent.Id, "Lina", 6, GameLanguage.French, "#FF8FB1", now);

        // A 9-year-old who explored the beach and the forest, with a realistic skill profile and review queue.
        var adam = Player.Create(parent.Id, "Adam", 9, GameLanguage.English, "#4FC3F7", now);
        var beach = WorldCatalog.Find("beach")!;
        var forest = WorldCatalog.Find("forest")!;
        var past = now.AddDays(-3);
        for (var i = 0; i < beach.StationCount; i++)
            adam.CompleteChallenge(beach, i, beach.Subject, 5, 5, adam.EffectiveDifficulty(beach.Subject), past);
        for (var i = 0; i < 3; i++)
            adam.CompleteChallenge(forest, i, forest.Subject, i == 2 ? 4 : 5, 5, adam.EffectiveDifficulty(forest.Subject), past);

        foreach (var (skill, subject, correct, wrong) in new[]
                 {
                     ("math.tables", Subject.Math, 9, 1), ("math.add_small", Subject.Math, 8, 0),
                     ("math.division", Subject.Math, 2, 4), ("lang.spelling", Subject.Language, 6, 2),
                     ("lang.anagram", Subject.Language, 1, 3)
                 })
        {
            for (var k = 0; k < correct; k++) adam.RecordAnswer(skill, subject, 3, true, false, past);
            for (var k = 0; k < wrong; k++) adam.RecordAnswer(skill, subject, 3, false, false, past);
        }
        adam.Purchase(AccessoryCatalog.Find("cap_blue")!, now);
        adam.Purchase(AccessoryCatalog.Find("pet_turtle")!, now);

        db.Players.AddRange(lina, adam);
    }

    private static void SeedTeacher(EduQuestDbContext db, IPasswordHasher hasher, DateTime now)
    {
        var teacher = Account.Create(TeacherEmail, "Mme Ben Ali", hasher.Hash(TeacherPassword), now, AccountRole.Teacher);
        db.Accounts.Add(teacher);

        var classroom = Classroom.Create(teacher.Id, "CE2 — Les Explorateurs", "CE2", now);
        var today = DateOnly.FromDateTime(now);
        classroom.AddAssignment("Tables de multiplication", Subject.Math, 5, today.AddDays(7), now);
        classroom.AddAssignment("Révisions de la semaine", Subject.Mixed, 8, today.AddDays(5), now);
        db.Classrooms.Add(classroom);

        string[] names = ["Yasmine", "Hugo", "Inès", "Rayan", "Chloé", "Sami"];
        string[] colors = ["#FFB74D", "#81C784", "#BA68C8", "#4DD0E1", "#F06292", "#AED581"];
        for (var i = 0; i < names.Length; i++)
        {
            var student = Player.Create(teacher.Id, names[i], 8, GameLanguage.French, colors[i], now);
            student.AssignToClassroom(classroom.Id);
            // Give the report something to show: a few answers with varied accuracy.
            for (var k = 0; k < 6; k++)
                student.RecordAnswer("math.tables", Subject.Math, 3, (k + i) % 3 != 0, false, now.AddDays(-1));
            db.Players.Add(student);
        }
    }

    private static void SeedAdminAndQuestionBank(EduQuestDbContext db, IPasswordHasher hasher, DateTime now)
    {
        var admin = Account.Create(AdminEmail, "Administrateur", hasher.Hash(AdminPassword), now, AccountRole.Admin);
        db.Accounts.Add(admin);

        db.CustomQuestions.AddRange(
            CustomQuestion.Create(admin.Id, Subject.Science, "sci.nature", GameLanguage.French, 1, 4,
                "Quelle est la couleur des feuilles au printemps ?", "🌳", "Vertes", ["Bleues", "Noires", "Violettes"],
                "La chlorophylle donne aux feuilles leur couleur verte.", now),
            CustomQuestion.Create(admin.Id, Subject.Science, "sci.space", GameLanguage.English, 2, 6,
                "Which planet do we live on?", "🌍", "Earth", ["Mars", "Venus", "Jupiter"],
                "Earth is the third planet from the Sun.", now),
            CustomQuestion.Create(admin.Id, Subject.Science, "sci.animals", GameLanguage.Arabic, 1, 5,
                "أيّ حيوان يعيش في البحر؟", "🌊", "السمكة", ["القطة", "الحصان", "البقرة"],
                "تتنفّس السمكة في الماء بواسطة الخياشيم.", now),
            CustomQuestion.Create(admin.Id, Subject.Math, "math.add_small", GameLanguage.Arabic, 1, 3,
                "كم يساوي ٣ + ٤ ؟", "🍎🍎🍎 + 🍎🍎🍎🍎", "7", ["6", "8", "5"],
                "نعدّ كل التفاحات: ثلاث ثم أربع، المجموع سبع.", now));
    }
}
