using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges;
using EduQuest.Application.Common;
using EduQuest.Application.Hints;
using EduQuest.Application.QuestionBank;
using EduQuest.Contracts;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Tests;

public class SkillTaggingTests
{
    [Fact]
    public void Every_generated_question_carries_a_catalogued_skill_in_every_language()
    {
        var rng = new SeededRandomSource(77);
        foreach (var generator in TestApp.AllGenerators())
        foreach (var lang in new[] { GameLanguage.French, GameLanguage.English, GameLanguage.Arabic })
        for (var d = 1; d <= 10; d++)
        for (var i = 0; i < 60; i++)
        {
            var q = generator.Generate(d, lang, rng);
            var skill = SkillCatalog.Find(q.SkillCode);
            Assert.NotNull(skill);
            Assert.Equal(generator.Subject, skill!.Subject);
            Assert.Equal(4, q.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void Every_catalogued_skill_can_be_generated()
    {
        var rng = new SeededRandomSource(3);
        var generators = TestApp.AllGenerators().ToDictionary(g => g.Subject);
        foreach (var skill in SkillCatalog.Items)
        {
            var q = generators[skill.Subject].Generate(5, GameLanguage.French, rng, skill.Code);
            Assert.Equal(skill.Code, q.SkillCode);
        }
    }

    [Fact]
    public void Arabic_questions_are_written_in_arabic()
    {
        var rng = new SeededRandomSource(8);
        foreach (var generator in TestApp.AllGenerators())
        {
            var q = generator.Generate(4, GameLanguage.Arabic, rng);
            Assert.True(q.Prompt.Any(c => c is >= '؀' and <= 'ۿ'), q.Prompt);
        }
    }
}

public class ChallengeFactoryV2Tests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_due_review_takes_the_last_slot_even_on_the_first_station()
    {
        var factory = new TestApp(5).Factory;
        var player = Player.Create(Guid.NewGuid(), "Sami", 9, GameLanguage.French, "#123456", Now);
        player.RecordAnswer("sci.space", Subject.Science, 5, false, false, Now.AddDays(-1));

        var session = factory.Create(player, WorldCatalog.Find("beach")!, 0, Now);
        var last = session.Questions[^1];
        Assert.True(last.IsReview);
        Assert.Equal("sci.space", last.SkillCode);
        Assert.All(session.Questions.Take(session.Questions.Count - 1), q => Assert.Equal(Subject.Math, q.Subject));
    }

    [Fact]
    public void The_weakest_skill_is_targeted()
    {
        var factory = new TestApp(5).Factory;
        var player = Player.Create(Guid.NewGuid(), "Sami", 9, GameLanguage.French, "#123456", Now);
        foreach (var skill in new[] { "math.tables", "math.division", "math.add_sub_100" })
            for (var i = 0; i < 8; i++) player.RecordAnswer(skill, Subject.Math, 7, skill != "math.division", false, Now);

        Assert.Equal("math.division", factory.WeakestSkill(player, Subject.Math, 7));
    }

    [Fact]
    public void Curated_bank_questions_are_mixed_into_challenges()
    {
        var app = new TestApp(11);
        var player = Player.Create(Guid.NewGuid(), "Sami", 9, GameLanguage.French, "#123456", Now);
        var custom = CustomQuestion.Create(Guid.NewGuid(), Subject.Math, "math.tables", GameLanguage.French, 1, 10,
            "Combien de pattes ont 3 chats ?", "🐱🐱🐱", "12", ["9", "6", "15"], "3 × 4 = 12", Now);

        var found = Enumerable.Range(0, 40)
            .Select(_ => app.Factory.Create(player, WorldCatalog.Find("beach")!, 0, Now, [custom]))
            .Any(s => s.Questions.Any(q => q.Prompt == custom.Prompt));
        Assert.True(found);
    }
}

public class HintTests
{
    private static HintContext Context(string answer, GameLanguage lang = GameLanguage.French) =>
        new(Subject.Math, "math.tables", "Table de multiplication :", "6 × 7 = ?", ["42", "41", "48", "36"], answer, 8, lang);

    [Theory]
    [InlineData("Pense à 6 × 7 = 42.", "answer_leak")]
    [InlineData("Va voir https://exemple.com", "link")]
    [InlineData("Tu es bête !", "blocked_word")]
    [InlineData("", "empty")]
    public void Unsafe_hints_are_rejected(string text, string reason)
    {
        var verdict = HintSafetyPolicy.Check(text, Context("42"));
        Assert.False(verdict.Accepted);
        Assert.Equal(reason, verdict.Reason);
    }

    [Fact]
    public void A_number_inside_another_number_is_not_a_leak()
    {
        Assert.True(HintSafetyPolicy.Check("Pense à la table de 7 et compte jusqu'à 420 si besoin.", Context("42")).Accepted);
        Assert.False(HintSafetyPolicy.Check("C'est un mot qui commence par chat.", Context("chat")).Accepted);
    }

    [Fact]
    public void Templates_cover_every_skill_and_respect_the_policy()
    {
        foreach (var skill in SkillCatalog.Items) Assert.Contains(skill.Code, TemplateHintProvider.CoveredSkills);
        foreach (var text in TemplateHintProvider.AllTexts())
            Assert.True(HintSafetyPolicy.Check(text, Context("zzz")).Accepted, text);
    }

    private static async Task<(TestApp App, Guid Account, Guid Player, ChallengeDto Challenge)> StartAsync()
    {
        var app = new TestApp();
        var account = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(account, new CreatePlayerRequest("Lina", 8, Lang.Fr, "#FF8FB1"), default);
        var challenge = await app.Challenges.StartAsync(account, child.Id, new StartChallengeRequest("beach", 0), default);
        return (app, account, child.Id, challenge);
    }

    [Fact]
    public async Task A_safe_ai_hint_is_served()
    {
        var (app, account, player, challenge) = await StartAsync();
        app.HintProviders.Add(new StubHintProvider("Compte doucement en t'aidant de tes doigts."));

        var hint = await app.Hints.GetHintAsync(account, player, challenge.SessionId, new HintRequest(0), default);
        Assert.Equal("ai", hint.Source);
    }

    [Fact]
    public async Task An_ai_hint_that_leaks_the_answer_falls_back_to_templates()
    {
        var (app, account, player, challenge) = await StartAsync();
        var answer = app.Sessions.Items.Single().Questions[0].CorrectAnswer;
        app.HintProviders.Add(new StubHintProvider($"La réponse est {answer} !"));

        var hint = await app.Hints.GetHintAsync(account, player, challenge.SessionId, new HintRequest(0), default);
        Assert.Equal("template", hint.Source);
        Assert.DoesNotContain(answer, hint.Text.Split(' ', ',', '.', '!', ':'));
    }

    [Fact]
    public async Task A_failing_ai_never_blocks_the_child_and_one_hint_per_question()
    {
        var (app, account, player, challenge) = await StartAsync();
        app.HintProviders.Add(new StubHintProvider(null, fail: true));

        var hint = await app.Hints.GetHintAsync(account, player, challenge.SessionId, new HintRequest(0), default);
        Assert.Equal("template", hint.Source);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            app.Hints.GetHintAsync(account, player, challenge.SessionId, new HintRequest(0), default));
        Assert.Equal(DomainErrors.HintAlreadyUsed, ex.Code);
    }
}

public class LearningLoopTests
{
    [Fact]
    public async Task Answers_feed_mastery_and_the_parent_sees_skills_and_live_events()
    {
        var app = new TestApp();
        var account = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(account, new CreatePlayerRequest("Lina", 8, Lang.Fr, "#FF8FB1"), default);
        var challenge = await app.Challenges.StartAsync(account, child.Id, new StartChallengeRequest("beach", 0), default);

        foreach (var q in app.Sessions.Items.Single().Questions.ToList())
            await app.Challenges.AnswerAsync(account, child.Id, challenge.SessionId, new AnswerRequest(q.Index, (q.CorrectIndex + 1) % 4), default);
        await app.Challenges.CompleteAsync(account, child.Id, challenge.SessionId, default);

        var stats = await app.Stats.GetAsync(account, child.Id, default);
        Assert.NotEmpty(stats.Skills);
        Assert.All(stats.Skills, s => Assert.Equal(0, s.AccuracyPercent));
        Assert.All(stats.Skills, s => Assert.True(s.Mastery < 70, $"{s.Code}={s.Mastery}"));
        Assert.NotEmpty(stats.ReviewQueue);

        Assert.Contains(app.Notifier.Sent, e => e.AccountId == account && e.Event.Kind == LiveEventKinds.ChallengeCompleted);
    }
}

public class AuthRoleTests
{
    [Fact]
    public async Task Teachers_can_register_admins_cannot_but_configured_admins_are_promoted()
    {
        var app = new TestApp();
        var teacher = await app.Auth.RegisterAsync(new RegisterRequest("prof@ecole.tn", "secret123", "Mme Amel", AccountKind.Teacher), default);
        Assert.Equal(AccountKind.Teacher, teacher.Role);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            app.Auth.RegisterAsync(new RegisterRequest("x@y.com", "secret123", "Hacker", AccountKind.Admin), default));

        var admin = await app.Auth.RegisterAsync(new RegisterRequest("admin@eduquest.local", "secret123", "Admin"), default);
        Assert.Equal(AccountKind.Admin, admin.Role);
    }
}

public class ClassroomServiceTests
{
    [Fact]
    public async Task Parents_cannot_manage_classrooms()
    {
        var app = new TestApp();
        var parent = app.NewAccount();
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            app.ClassroomService.CreateAsync(parent, new CreateClassroomRequest("CE2", "CE2"), default));
    }

    [Fact]
    public async Task Homework_is_tracked_for_students_and_the_teacher()
    {
        var app = new TestApp();
        var teacher = app.NewAccount(AccountRole.Teacher);
        var classroom = await app.ClassroomService.CreateAsync(teacher, new CreateClassroomRequest("CE2 B", "CE2"), default);
        var students = await app.ClassroomService.AddStudentsAsync(teacher, classroom.Id,
            new AddStudentsRequest(["Yasmine", "Omar", "Ines"], 8, Lang.Fr), default);
        Assert.Equal(3, students.Count);
        Assert.Empty(await app.PlayerService.ListAsync(teacher, default)); // students are not family profiles

        await app.ClassroomService.AddAssignmentAsync(teacher, classroom.Id,
            new CreateAssignmentRequest("Lecture de la semaine", SubjectKind.Language, 1, DateOnly.FromDateTime(app.Clock.UtcNow).AddDays(7)), default);

        var yasmine = students[0].Id;
        var state = await app.PlayerService.GetStateAsync(teacher, yasmine, default);
        Assert.Equal("forest", state.Recommended!.ZoneCode); // homework subject first
        Assert.Equal(0, state.Assignments.Single().Done);

        app.Clock.UtcNow = app.Clock.UtcNow.AddMinutes(5);
        var challenge = await app.Challenges.StartAsync(teacher, yasmine, new StartChallengeRequest("forest", 0), default);
        await app.Challenges.CompleteAsync(teacher, yasmine, challenge.SessionId, default);

        state = await app.PlayerService.GetStateAsync(teacher, yasmine, default);
        Assert.Equal(1, state.Assignments.Single().Done);

        var report = await app.ClassroomService.GetReportAsync(teacher, classroom.Id, default);
        Assert.Equal(3, report.Students.Count);
        Assert.Equal(1, report.Assignments.Single().CompletedStudents);
        Assert.Equal(1, report.Students.Single(s => s.Name == "Yasmine").Assignments.Single().Done);
    }

    [Fact]
    public async Task A_teacher_cannot_see_another_teachers_class()
    {
        var app = new TestApp();
        var t1 = app.NewAccount(AccountRole.Teacher);
        var t2 = app.NewAccount(AccountRole.Teacher);
        var classroom = await app.ClassroomService.CreateAsync(t1, new CreateClassroomRequest("CM1", "CM1"), default);
        await Assert.ThrowsAsync<NotFoundException>(() => app.ClassroomService.GetReportAsync(t2, classroom.Id, default));
    }
}

public class QuestionBankTests
{
    private const string Csv = """
        subject;skill;language;min;max;prompt;visual;answer;wrong1;wrong2;wrong3;explanation
        science;sci.space;fr;4;8;"Quelle planète a de grands anneaux ?";🪐;Saturne;Mars;Vénus;Mercure;"Saturne a des anneaux; on les voit au télescope."
        math;math.tables;en;5;7;What is 7 × 8?;;56;54;64;48;7 × 8 = 56
        history;;fr;1;3;Question;;a;b;c;d;
        logic;logic.patterns;ar;2;1;ما الشكل التالي؟;;🔴;🔵;🟢;🟡;
        """;

    [Fact]
    public async Task Csv_import_creates_valid_rows_and_reports_errors_by_line()
    {
        var app = new TestApp();
        var admin = app.NewAccount(AccountRole.Admin);

        var report = await app.Bank.ImportCsvAsync(admin, new ImportCsvRequest(Csv), default);

        Assert.Equal(2, report.Created);
        Assert.Equal(2, report.Rejected);
        Assert.Contains(report.Errors, e => e.Line == 4 && e.Message.Contains("subject"));
        Assert.Contains(report.Errors, e => e.Line == 5 && e.Message.Contains("difficulty"));
        Assert.Contains(app.Questions.Items, q => q.Explanation == "Saturne a des anneaux; on les voit au télescope.");
    }

    [Fact]
    public async Task Only_admins_can_edit_the_bank()
    {
        var app = new TestApp();
        var parent = app.NewAccount();
        await Assert.ThrowsAsync<ForbiddenException>(() => app.Bank.ImportCsvAsync(parent, new ImportCsvRequest(Csv), default));
    }

    [Fact]
    public void Csv_reader_handles_quotes_and_both_delimiters()
    {
        var rows = CsvReader.Parse("a,b,c\n\"x, y\",\"he said \"\"hi\"\"\",z\n");
        Assert.Equal("x, y", rows[1].Fields[0]);
        Assert.Equal("he said \"hi\"", rows[1].Fields[1]);
        Assert.Equal(3, CsvReader.Parse("a;b;c\n1;2;3")[1].Fields.Count);
    }
}

public class PrivacyTests
{
    [Fact]
    public async Task Export_contains_everything_and_erasure_requires_the_password()
    {
        var app = new TestApp();
        var account = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(account, new CreatePlayerRequest("Lina", 7, Lang.Fr, "#FF8FB1"), default);
        var challenge = await app.Challenges.StartAsync(account, child.Id, new StartChallengeRequest("beach", 0), default);
        await app.Challenges.CompleteAsync(account, child.Id, challenge.SessionId, default);

        var export = await app.Privacy.ExportAsync(account, default);
        Assert.Equal("Lina", export.Players.Single().Settings.DisplayName);
        Assert.Single(export.Players.Single().Sessions);

        await Assert.ThrowsAsync<UnauthorizedException>(() => app.Privacy.DeleteAccountAsync(account, new DeleteAccountRequest("wrong"), default));
        await app.Privacy.DeleteAccountAsync(account, new DeleteAccountRequest("secret123"), default);
        Assert.Empty(app.Players.Items);
        Assert.Empty(app.Parents.Items);
    }

    [Fact]
    public async Task Retention_purges_old_and_abandoned_sessions()
    {
        var app = new TestApp();
        var account = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(account, new CreatePlayerRequest("Lina", 7, Lang.Fr, "#FF8FB1"), default);
        await app.Challenges.StartAsync(account, child.Id, new StartChallengeRequest("beach", 0), default); // abandoned

        app.Clock.UtcNow = app.Clock.UtcNow.AddDays(3);
        var purged = await new Services.DataRetentionService(app.Sessions, app.Clock, new Services.RetentionOptions()).PurgeAsync(default);
        Assert.Equal(1, purged);
        Assert.Empty(app.Sessions.Items);
    }
}
