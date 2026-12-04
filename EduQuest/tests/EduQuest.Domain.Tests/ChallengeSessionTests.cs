using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Tests;

public class ChallengeSessionTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc);

    private static ChallengeSession NewSession(int questions = 3) =>
        ChallengeSession.Start(Guid.NewGuid(), "beach", 0, Subject.Math, 3,
            Enumerable.Range(0, questions).Select(i =>
                new ChallengeQuestion(Subject.Math, $"{i} + 1 = ?", null, [$"{i + 1}", $"{i + 2}"], 0, $"{i} + 1 = {i + 1}")),
            Now);

    [Fact]
    public void Questions_are_indexed_in_order()
    {
        var session = NewSession();
        Assert.Equal(new[] { 0, 1, 2 }, session.Questions.Select(q => q.Index).ToArray());
    }

    [Fact]
    public void Answers_are_graded_once()
    {
        var session = NewSession();
        Assert.True(session.Answer(0, 0, Now).IsCorrect == true);
        Assert.True(session.Answer(1, 1, Now).IsCorrect == false);

        Assert.Equal(DomainErrors.QuestionAnswered, Assert.Throws<DomainException>(() => session.Answer(0, 1, Now)).Code);
        Assert.Equal(DomainErrors.InvalidAnswer, Assert.Throws<DomainException>(() => session.Answer(2, 7, Now)).Code);
        Assert.Equal(DomainErrors.InvalidAnswer, Assert.Throws<DomainException>(() => session.Answer(9, 0, Now)).Code);
    }

    [Fact]
    public void Completion_counts_unanswered_questions_as_wrong()
    {
        var session = NewSession();
        session.Answer(0, 0, Now);
        var (correct, total) = session.Complete(Now);

        Assert.Equal(1, correct);
        Assert.Equal(3, total);
        Assert.True(session.IsCompleted);
        Assert.Equal(DomainErrors.SessionCompleted, Assert.Throws<DomainException>(() => session.Complete(Now)).Code);
    }

    [Fact]
    public void Old_sessions_expire()
    {
        var session = NewSession();
        Assert.Equal(DomainErrors.SessionExpired,
            Assert.Throws<DomainException>(() => session.Answer(0, 0, Now.AddHours(3))).Code);
    }

    [Fact]
    public void Question_requires_a_valid_correct_index()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ChallengeQuestion(Subject.Math, "?", null, ["a", "b"], 5, ""));
    }
}
