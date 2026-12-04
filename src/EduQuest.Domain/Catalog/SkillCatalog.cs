using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Catalog;

/// <summary>A fine-grained competency (e.g. "times tables"), the unit of mastery tracking and spaced review.</summary>
public sealed record SkillDefinition(string Code, Subject Subject, string Emoji, LocalizedText Name);

/// <summary>
/// Every question is tagged with exactly one skill. Mastery and review are tracked per skill,
/// which tells parents and teachers precisely what to practise ("times tables", not just "maths").
/// </summary>
public static class SkillCatalog
{
    public static readonly IReadOnlyList<SkillDefinition> Items =
    [
        // Maths
        new("math.counting", Subject.Math, "🔢", new("Compter des objets", "Counting objects", "عدّ الأشياء")),
        new("math.add_small", Subject.Math, "➕", new("Additions jusqu'à 10", "Sums up to 10", "الجمع حتى 10")),
        new("math.add_sub_20", Subject.Math, "➖", new("Additions et soustractions jusqu'à 20", "Add & subtract within 20", "الجمع والطرح حتى 20")),
        new("math.add_sub_100", Subject.Math, "💯", new("Additions et soustractions jusqu'à 100", "Add & subtract within 100", "الجمع والطرح حتى 100")),
        new("math.doubles", Subject.Math, "✌️", new("Les doubles", "Doubles", "الضعف")),
        new("math.tables", Subject.Math, "✖️", new("Tables de multiplication", "Times tables", "جداول الضرب")),
        new("math.division", Subject.Math, "➗", new("Divisions exactes", "Exact division", "القسمة")),
        new("math.long_mult", Subject.Math, "🧮", new("Multiplications à 2 chiffres", "Two-digit multiplication", "الضرب بعددين")),
        new("math.word_problems", Subject.Math, "📜", new("Problèmes", "Word problems", "المسائل")),
        new("math.missing_factor", Subject.Math, "❓", new("Facteur manquant", "Missing factor", "العامل المجهول")),
        new("math.fractions", Subject.Math, "🍕", new("Fractions d'un nombre", "Fractions of a number", "كسور عدد")),
        new("math.percentages", Subject.Math, "％", new("Pourcentages", "Percentages", "النسب المئوية")),
        new("math.order_ops", Subject.Math, "🧠", new("Priorités opératoires", "Order of operations", "أولوية العمليات")),
        new("math.add_sub_1000", Subject.Math, "🏔️", new("Calculs jusqu'à 1000", "Sums within 1000", "الحساب حتى 1000")),
        // Language
        new("lang.picture_word", Subject.Language, "🖼️", new("Associer image et mot", "Picture–word matching", "ربط الصورة بالكلمة")),
        new("lang.first_letter", Subject.Language, "🔤", new("Première lettre", "First letter", "الحرف الأول")),
        new("lang.missing_letter", Subject.Language, "🧩", new("Lettre manquante", "Missing letter", "الحرف الناقص")),
        new("lang.spelling", Subject.Language, "✍️", new("Orthographe", "Spelling", "الإملاء")),
        new("lang.anagram", Subject.Language, "🔀", new("Anagrammes", "Anagrams", "ترتيب الحروف")),
        new("lang.alphabetical", Subject.Language, "📚", new("Ordre alphabétique", "Alphabetical order", "الترتيب الأبجدي")),
        // Logic
        new("logic.patterns", Subject.Logic, "🔴", new("Motifs", "Patterns", "الأنماط")),
        new("logic.odd_one_out", Subject.Logic, "🕵️", new("Trouver l'intrus", "Odd one out", "الدخيل")),
        new("logic.compare", Subject.Logic, "⚖️", new("Comparer des nombres", "Comparing numbers", "مقارنة الأعداد")),
        new("logic.arithmetic_seq", Subject.Logic, "📈", new("Suites additives", "Adding sequences", "المتتاليات الحسابية")),
        new("logic.geometric_seq", Subject.Logic, "🚀", new("Suites multiplicatives", "Multiplying sequences", "المتتاليات الهندسية")),
        new("logic.growing_seq", Subject.Logic, "🪜", new("Suites à pas croissant", "Growing steps", "متتاليات بخطوة متزايدة")),
        new("logic.squares", Subject.Logic, "⏹️", new("Nombres carrés", "Square numbers", "الأعداد المربعة")),
        new("logic.alternating", Subject.Logic, "🔁", new("Suites alternées", "Alternating sequences", "المتتاليات المتناوبة")),
        // Science
        new("sci.animals", Subject.Science, "🐾", new("Les animaux", "Animals", "الحيوانات")),
        new("sci.body", Subject.Science, "🫀", new("Le corps humain", "The human body", "جسم الإنسان")),
        new("sci.nature", Subject.Science, "🌱", new("Nature et matière", "Nature & matter", "الطبيعة والمادة")),
        new("sci.space", Subject.Science, "🪐", new("Terre et espace", "Earth & space", "الأرض والفضاء")),
        new("sci.time", Subject.Science, "📅", new("Le temps et le calendrier", "Time & calendar", "الوقت والتقويم"))
    ];

    public static SkillDefinition? Find(string code) => Items.FirstOrDefault(s => s.Code == code);

    public static IEnumerable<SkillDefinition> For(Subject subject) => Items.Where(s => s.Subject == subject);

    public static Subject SubjectOf(string code) => Find(code)?.Subject ?? Subject.Mixed;
}
