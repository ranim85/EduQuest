using EduQuest.Domain.Catalog;
using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Domain.Tests;

public class MasteryRulesTests
{
    [Fact]
    public void An_item_at_the_childs_level_is_a_coin_flip()
    {
        Assert.Equal(0.5, MasteryRules.ExpectedSuccess(MasteryRules.ItemRating(5), 5), 3);
        Assert.True(MasteryRules.ExpectedSuccess(1500, 2) > 0.9);
        Assert.True(MasteryRules.ExpectedSuccess(800, 9) < 0.1);
    }

    [Fact]
    public void Surprising_results_move_the_rating_more()
    {
        var rating = MasteryRules.ItemRating(5);
        var expectedWin = MasteryRules.Update(rating + 300, 5, correct: true, attempts: 20) - (rating + 300);
        var surpriseWin = MasteryRules.Update(rating - 300, 5, correct: true, attempts: 20) - (rating - 300);
        Assert.True(surpriseWin > expectedWin);
        Assert.True(MasteryRules.Update(rating, 5, correct: false, attempts: 20) < rating);
    }

    [Fact]
    public void Ratings_stay_within_bounds()
    {
        var r = MasteryRules.MaxRating;
        Assert.Equal(MasteryRules.MaxRating, MasteryRules.Update(r, 1, true, 0));
        Assert.Equal(MasteryRules.MinRating, MasteryRules.Update(MasteryRules.MinRating, 10, false, 0));
    }

    [Theory]
    [InlineData(ReviewBox.Box1, 1)]
    [InlineData(ReviewBox.Box3, 7)]
    [InlineData(ReviewBox.Box5, 30)]
    public void Leitner_intervals_grow(ReviewBox box, int days) => Assert.Equal(days, MasteryRules.IntervalDays(box));

    [Fact]
    public void Every_skill_belongs_to_a_real_subject_and_codes_are_unique()
    {
        Assert.Equal(SkillCatalog.Items.Count, SkillCatalog.Items.Select(s => s.Code).Distinct().Count());
        Assert.All(SkillCatalog.Items, s => Assert.NotEqual(Subject.Mixed, s.Subject));
        foreach (var subject in new[] { Subject.Math, Subject.Language, Subject.Logic, Subject.Science })
            Assert.True(SkillCatalog.For(subject).Count() >= 5);
    }
}

public class KnowledgeTracingTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    private static Player NewPlayer() => Player.Create(Guid.NewGuid(), "Lina", 8, GameLanguage.French, "#FF8800", Now);

    [Fact]
    public void Answers_update_the_skill_mastery()
    {
        var p = NewPlayer();
        Assert.Null(p.MasteryPercent("math.tables"));

        for (var i = 0; i < 6; i++) p.RecordAnswer("math.tables", Subject.Math, 5, true, false, Now);
        var high = p.MasteryPercent("math.tables")!.Value;

        for (var i = 0; i < 6; i++) p.RecordAnswer("math.tables", Subject.Math, 5, false, false, Now);
        var low = p.MasteryPercent("math.tables")!.Value;

        Assert.True(high > 65, $"high={high}"); // cautious: mastery needs evidence
        Assert.True(low < high);
        Assert.Equal(12, p.MasteryOf("math.tables")!.Attempts);
        Assert.Equal(6, p.MasteryOf("math.tables")!.Correct);
    }

    [Fact]
    public void A_mistake_schedules_a_review_for_tomorrow()
    {
        var p = NewPlayer();
        p.RecordAnswer("lang.spelling", Subject.Language, 4, false, false, Now);

        Assert.Empty(p.DueReviews(Today));
        var due = Assert.Single(p.DueReviews(Today.AddDays(1)));
        Assert.Equal("lang.spelling", due.SkillCode);
        Assert.Equal(ReviewBox.Box1, due.Box);
    }

    [Fact]
    public void Successful_reviews_climb_the_leitner_boxes_and_graduate()
    {
        var p = NewPlayer();
        p.RecordAnswer("logic.patterns", Subject.Logic, 3, false, false, Now);

        var day = Now;
        for (var expectedBox = 2; expectedBox <= 5; expectedBox++)
        {
            var item = p.Reviews.Single();
            day = day.AddDays((item.DueDate.DayNumber - DateOnly.FromDateTime(day).DayNumber));
            p.RecordAnswer("logic.patterns", Subject.Logic, 3, true, true, day);
            Assert.Equal((ReviewBox)expectedBox, p.Reviews.Single().Box);
        }

        var last = p.Reviews.Single();
        day = day.AddDays(last.DueDate.DayNumber - DateOnly.FromDateTime(day).DayNumber);
        p.RecordAnswer("logic.patterns", Subject.Logic, 3, true, true, day);

        Assert.Empty(p.Reviews);
        Assert.Equal(5, p.ReviewsPassed);
    }

    [Fact]
    public void A_new_mistake_sends_the_skill_back_to_box_1()
    {
        var p = NewPlayer();
        p.RecordAnswer("sci.space", Subject.Science, 5, false, false, Now);
        p.RecordAnswer("sci.space", Subject.Science, 5, true, true, Now.AddDays(1));
        Assert.Equal(ReviewBox.Box2, p.Reviews.Single().Box);

        p.RecordAnswer("sci.space", Subject.Science, 5, false, false, Now.AddDays(2));
        Assert.Equal(ReviewBox.Box1, p.Reviews.Single().Box);
    }

    [Fact]
    public void The_review_queue_is_bounded()
    {
        var p = NewPlayer();
        for (var i = 0; i < MasteryRules.MaxReviewItems + 10; i++)
            p.RecordAnswer($"custom.skill{i}", Subject.Math, 3, false, false, Now);
        Assert.Equal(MasteryRules.MaxReviewItems, p.Reviews.Count);
    }

    [Fact]
    public void Accessibility_options_are_stored_per_child()
    {
        var p = NewPlayer();
        p.UpdateAccessibility(true, false, true, false);
        Assert.True(p.Accessibility.DyslexiaFriendlyFont);
        Assert.True(p.Accessibility.ReduceMotion);
        Assert.False(p.Accessibility.HighContrast);
    }
}

public class HintTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private static ChallengeSession NewSession() =>
        ChallengeSession.Start(Guid.NewGuid(), "beach", 0, Subject.Math, 3,
            [new ChallengeQuestion(Subject.Math, "2 + 2 = ?", null, ["4", "5"], 0, "2 + 2 = 4", "math.add_small")], Now);

    [Fact]
    public void One_hint_per_question_and_only_before_answering()
    {
        var session = NewSession();
        Assert.True(session.UseHint(0, Now).HintUsed);
        Assert.Equal(DomainErrors.HintAlreadyUsed, Assert.Throws<DomainException>(() => session.UseHint(0, Now)).Code);
        Assert.Equal(1, session.HintsUsed);

        var other = NewSession();
        other.Answer(0, 0, Now);
        Assert.Equal(DomainErrors.QuestionAnswered, Assert.Throws<DomainException>(() => other.UseHint(0, Now)).Code);
    }

    [Fact]
    public void Questions_carry_their_skill()
    {
        Assert.Equal("math.add_small", NewSession().Questions[0].SkillCode);
        Assert.Equal("4", NewSession().Questions[0].CorrectAnswer);
    }
}

public class ClassroomTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    [Fact]
    public void Teacher_accounts_can_own_many_more_profiles()
    {
        var parent = Account.Create("p@x.com", "Parent", "hash", Now);
        var teacher = Account.Create("t@x.com", "Teacher", "hash", Now, AccountRole.Teacher);
        Assert.Equal(6, parent.MaxProfiles);
        Assert.True(teacher.MaxProfiles >= 35);
    }

    [Fact]
    public void Assignments_count_only_matching_challenges_in_their_window()
    {
        var classroom = Classroom.Create(Guid.NewGuid(), "CE2 B", "CE2", Now);
        var homework = classroom.AddAssignment("Lecture de la semaine", Subject.Language, 3, Today.AddDays(7), Now);

        Assert.True(homework.Counts(Subject.Language, Now.AddDays(1)));
        Assert.False(homework.Counts(Subject.Math, Now.AddDays(1)));
        Assert.False(homework.Counts(Subject.Language, Now.AddDays(-1)));
        Assert.False(homework.Counts(Subject.Language, Now.AddDays(10)));

        var anything = classroom.AddAssignment("Révisions libres", Subject.Mixed, 5, Today.AddDays(3), Now);
        Assert.True(anything.Counts(Subject.Science, Now.AddHours(2)));
        Assert.Equal(2, classroom.ActiveAssignments(Today).Count);
    }

    [Theory]
    [InlineData("A", 3, 7)]
    [InlineData("Lecture", 0, 7)]
    [InlineData("Lecture", 3, -1)]
    public void Invalid_assignments_are_rejected(string title, int target, int dueInDays)
    {
        var classroom = Classroom.Create(Guid.NewGuid(), "CE2 B", "CE2", Now);
        Assert.Equal(DomainErrors.InvalidAssignment, Assert.Throws<DomainException>(() =>
            classroom.AddAssignment(title, Subject.Language, target, Today.AddDays(dueInDays), Now)).Code);
    }
}

public class CustomQuestionTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_valid_question_is_created()
    {
        var q = CustomQuestion.Create(Guid.NewGuid(), Subject.Science, "sci.space", GameLanguage.French, 4, 8,
            "Quelle planète a des anneaux bien visibles ?", "🪐", "Saturne", ["Mars", "Vénus", "Mercure"], "Saturne a de grands anneaux.", Now);
        Assert.True(q.Fits(Subject.Science, GameLanguage.French, 6));
        Assert.False(q.Fits(Subject.Science, GameLanguage.English, 6));
        Assert.False(q.Fits(Subject.Science, GameLanguage.French, 9));
    }

    [Fact]
    public void Every_rule_violation_is_reported_at_once()
    {
        var ex = Assert.Throws<DomainException>(() => CustomQuestion.Create(Guid.NewGuid(), Subject.Mixed, "math.tables",
            GameLanguage.French, 8, 3, "?", null, "4", ["4", "5"], "", Now));
        Assert.Equal(DomainErrors.InvalidQuestion, ex.Code);
        Assert.Contains("subject", ex.Message);
        Assert.Contains("difficulty", ex.Message);
        Assert.Contains("prompt", ex.Message);
        Assert.Contains("3 wrong answers", ex.Message);
    }
}
