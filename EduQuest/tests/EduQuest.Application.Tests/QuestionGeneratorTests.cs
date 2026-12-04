using System.Text.RegularExpressions;
using EduQuest.Application.Challenges;
using EduQuest.Application.Challenges.Generators;
using EduQuest.Application.Common;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Tests;

public class QuestionGeneratorTests
{
    private static readonly GameLanguage[] Languages = [GameLanguage.French, GameLanguage.English, GameLanguage.Arabic];

    [Fact]
    public void Every_generator_produces_well_formed_questions_at_every_difficulty()
    {
        var rng = new SeededRandomSource(42);
        foreach (var generator in TestApp.AllGenerators())
        foreach (var lang in Languages)
        for (var difficulty = 1; difficulty <= 10; difficulty++)
        for (var i = 0; i < 150; i++)
        {
            var q = generator.Generate(difficulty, lang, rng);
            Assert.Equal(generator.Subject, q.Subject);
            Assert.Equal(4, q.Options.Count);
            Assert.Equal(4, q.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.InRange(q.CorrectIndex, 0, 3);
            Assert.False(string.IsNullOrWhiteSpace(q.Prompt));
            Assert.False(string.IsNullOrWhiteSpace(q.Explanation));
        }
    }

    [Fact]
    public void Arithmetic_answers_are_mathematically_correct()
    {
        var pattern = new Regex(@"^(\d+) ([+−×÷]) (\d+) = \?$");
        var rng = new SeededRandomSource(7);
        var generator = new MathQuestionGenerator();
        var checkedCount = 0;

        for (var difficulty = 2; difficulty <= 10; difficulty++)
        for (var i = 0; i < 300; i++)
        {
            var q = generator.Generate(difficulty, GameLanguage.French, rng);
            var match = pattern.Match(q.Visual ?? string.Empty);
            if (!match.Success) continue;

            var a = int.Parse(match.Groups[1].Value);
            var b = int.Parse(match.Groups[3].Value);
            var expected = match.Groups[2].Value switch
            {
                "+" => a + b,
                "−" => a - b,
                "×" => a * b,
                _ => a / b
            };
            if (match.Groups[2].Value == "÷") Assert.Equal(0, a % b);
            Assert.Equal(expected.ToString(), q.Options[q.CorrectIndex]);
            Assert.True(expected >= 0);
            checkedCount++;
        }
        Assert.True(checkedCount > 500);
    }

    [Fact]
    public void Youngest_players_only_get_small_numbers()
    {
        var rng = new SeededRandomSource(3);
        var generator = new MathQuestionGenerator();
        for (var i = 0; i < 300; i++)
        {
            var q = generator.Generate(1, GameLanguage.French, rng);
            Assert.True(int.Parse(q.Options[q.CorrectIndex]) <= 10);
        }
    }

    [Fact]
    public void Misspellings_never_match_the_real_word()
    {
        var rng = new SeededRandomSource(5);
        foreach (var word in new[] { "chien", "éléphant", "papillon", "strawberry", "cat" })
        {
            var wrong = LanguageQuestionGenerator.Misspellings(word, rng).ToList();
            Assert.Equal(3, wrong.Count);
            Assert.DoesNotContain(word, wrong);
        }
    }

    [Fact]
    public void Questions_follow_the_player_language()
    {
        var rng = new SeededRandomSource(9);
        var science = new ScienceQuestionGenerator();
        var fr = science.Generate(5, GameLanguage.French, rng);
        var en = science.Generate(5, GameLanguage.English, rng);
        Assert.Contains("Bonne réponse", fr.Explanation);
        Assert.Contains("Correct answer", en.Explanation);
    }
}

public class ChallengeFactoryTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc);

    private static Player NewPlayer(int age) => Player.Create(Guid.NewGuid(), "Sami", age, GameLanguage.French, "#123456", Now);

    [Theory]
    [InlineData(4, 4)]
    [InlineData(5, 4)]
    [InlineData(8, 5)]
    [InlineData(11, 5)]
    public void Question_count_depends_on_age(int age, int expectedCount)
    {
        var factory = new TestApp().Factory;
        var session = factory.Create(NewPlayer(age), WorldCatalog.Find("beach")!, 0, Now);
        Assert.Equal(expectedCount, session.Questions.Count);
    }

    [Fact]
    public void Later_stations_are_harder()
    {
        var factory = new TestApp().Factory;
        var player = NewPlayer(8);
        var beach = WorldCatalog.Find("beach")!;
        var first = factory.Create(player, beach, 0, Now);
        var boss = factory.Create(player, beach, 4, Now);
        Assert.Equal(first.Difficulty + 2, boss.Difficulty);
    }

    [Fact]
    public void Castle_mixes_every_subject()
    {
        var factory = new TestApp().Factory;
        var session = factory.Create(NewPlayer(10), WorldCatalog.Find("castle")!, 0, Now);
        Assert.Equal(Subject.Mixed, session.Subject);
        Assert.True(session.Questions.Select(q => q.Subject).Distinct().Count() >= 4);
    }

    [Fact]
    public void Key_station_and_later_include_one_review_question_from_another_subject()
    {
        var factory = new TestApp(21).Factory;
        var player = NewPlayer(9);
        var forest = WorldCatalog.Find("forest")!;

        var early = factory.Create(player, forest, 1, Now);
        Assert.All(early.Questions, q => Assert.Equal(Subject.Language, q.Subject));

        var later = factory.Create(player, forest, 3, Now);
        Assert.Single(later.Questions.Where(q => q.Subject != Subject.Language));
        Assert.NotEqual(Subject.Language, later.Questions[^1].Subject);
    }

    [Fact]
    public void A_challenge_has_no_duplicate_questions()
    {
        var factory = new TestApp(99).Factory;
        for (var i = 0; i < 50; i++)
        {
            var session = factory.Create(NewPlayer(9), WorldCatalog.Find("beach")!, 0, Now);
            var keys = session.Questions.Select(q => $"{q.Prompt}|{q.Visual}").ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
        }
    }
}
