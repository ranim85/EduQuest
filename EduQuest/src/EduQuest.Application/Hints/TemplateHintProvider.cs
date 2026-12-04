using EduQuest.Application.Abstractions;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Hints;

/// <summary>
/// Offline hints written by hand for every skill (French, English, Arabic). Always available, deterministic,
/// used when no AI model is configured or when the model's answer is rejected by <see cref="HintSafetyPolicy"/>.
/// They teach a strategy and never contain an answer.
/// </summary>
public sealed class TemplateHintProvider : IHintProvider
{
    public string Name => "template";
    public int Order => 100;

    private static readonly Dictionary<string, (string Fr, string En, string Ar)> BySkill = new()
    {
        ["math.counting"] = ("Touche chaque objet du doigt en comptant à voix haute.", "Point at each object as you count out loud.", "المس كل شيء بإصبعك وأنت تعدّ بصوت عالٍ."),
        ["math.add_small"] = ("Pars du plus grand nombre et compte la suite sur tes doigts.", "Start from the bigger number and count on with your fingers.", "ابدأ من العدد الأكبر ثم أكمل العدّ على أصابعك."),
        ["math.add_sub_20"] = ("Pour enlever, compte à rebours ; pour ajouter, compte en avançant.", "To take away, count backwards; to add, count forwards.", "عند الطرح عُدّ إلى الوراء، وعند الجمع عُدّ إلى الأمام."),
        ["math.add_sub_100"] = ("Calcule d'abord les dizaines, puis les unités.", "Work out the tens first, then the ones.", "احسب العشرات أولًا ثم الآحاد."),
        ["math.doubles"] = ("Le double, c'est le nombre ajouté à lui-même.", "Double means adding the number to itself.", "الضعف هو العدد مضافًا إلى نفسه."),
        ["math.tables"] = ("Récite la table depuis un résultat que tu connais déjà.", "Say the times table from a result you already know.", "ردّد جدول الضرب انطلاقًا من نتيجة تعرفها."),
        ["math.division"] = ("Cherche quel nombre, multiplié par le diviseur, donne le grand nombre.", "Find which number times the divisor gives the big number.", "ابحث عن العدد الذي إذا ضربته في المقسوم عليه أعطاك العدد الكبير."),
        ["math.long_mult"] = ("Multiplie les dizaines, puis les unités, puis additionne.", "Multiply the tens, then the ones, then add them up.", "اضرب العشرات ثم الآحاد ثم اجمع النتيجتين."),
        ["math.word_problems"] = ("Repère les nombres de l'histoire : faut-il ajouter, enlever, multiplier ou partager ?", "Find the numbers in the story: do you add, take away, multiply or share?", "حدّد الأعداد في القصة: هل نجمع أم نطرح أم نضرب أم نقسم؟"),
        ["math.missing_factor"] = ("Pense à la table de multiplication du nombre que tu connais.", "Think of the times table of the number you know.", "فكّر في جدول ضرب العدد الذي تعرفه."),
        ["math.fractions"] = ("La moitié, c'est partager en 2 ; le tiers en 3 ; le quart en 4.", "Half means sharing into 2; a third into 3; a quarter into 4.", "النصف يعني القسمة على 2، والثلث على 3، والربع على 4."),
        ["math.percentages"] = ("10 %, c'est un dixième ; 50 %, la moitié ; 25 %, un quart.", "10% is one tenth; 50% is half; 25% is a quarter.", "10% هي العُشر، و50% هي النصف، و25% هي الربع."),
        ["math.order_ops"] = ("Fais toujours la multiplication avant l'addition.", "Always multiply before you add.", "اضرب دائمًا قبل أن تجمع."),
        ["math.add_sub_1000"] = ("Calcule les centaines, puis les dizaines, puis les unités.", "Work out the hundreds, then the tens, then the ones.", "احسب المئات ثم العشرات ثم الآحاد."),
        ["lang.picture_word"] = ("Dis le nom de l'image à voix haute et écoute son premier son.", "Say the picture's name out loud and listen to its first sound.", "انطق اسم الصورة بصوت عالٍ واستمع إلى أول صوت فيه."),
        ["lang.first_letter"] = ("Prononce le mot très lentement : quel est le tout premier son ?", "Say the word very slowly: what is the very first sound?", "انطق الكلمة ببطء شديد: ما أول صوت تسمعه؟"),
        ["lang.missing_letter"] = ("Lis le mot en entier à voix haute : quel son manque-t-il ?", "Read the whole word out loud: which sound is missing?", "اقرأ الكلمة كاملة بصوت عالٍ: أيّ صوت ناقص؟"),
        ["lang.spelling"] = ("Regarde chaque lettre : une lettre en trop, en moins ou à l'envers ?", "Check each letter: one too many, one missing, or swapped?", "انظر إلى كل حرف: هل هناك حرف زائد أو ناقص أو مقلوب؟"),
        ["lang.anagram"] = ("Trouve d'abord la première lettre du mot en pensant à l'image.", "First find the word's first letter by thinking of the picture.", "ابحث أولًا عن الحرف الأول من الكلمة وأنت تفكر في الصورة."),
        ["lang.alphabetical"] = ("Compare les premières lettres ; si elles sont pareilles, regarde la deuxième.", "Compare the first letters; if they match, look at the second one.", "قارن الحروف الأولى، وإذا تشابهت انظر إلى الحرف الثاني."),
        ["logic.patterns"] = ("Dis les formes à voix haute : quel groupe se répète ?", "Say the shapes out loud: which group repeats?", "سمِّ الأشكال بصوت عالٍ: أيّ مجموعة تتكرر؟"),
        ["logic.odd_one_out"] = ("Cherche ce que trois images ont en commun.", "Look for what three pictures have in common.", "ابحث عمّا تشترك فيه ثلاث صور."),
        ["logic.compare"] = ("Compare d'abord le nombre de chiffres, puis le premier chiffre.", "Compare how many digits first, then the first digit.", "قارن أولًا عدد الأرقام ثم الرقم الأول."),
        ["logic.arithmetic_seq"] = ("Calcule l'écart entre deux nombres qui se suivent.", "Work out the gap between two numbers next to each other.", "احسب الفرق بين عددين متتاليين."),
        ["logic.geometric_seq"] = ("Chaque nombre est-il 2 ou 3 fois plus grand que le précédent ?", "Is each number 2 or 3 times bigger than the one before?", "هل كل عدد أكبر بمرتين أو ثلاث مرات من العدد الذي قبله؟"),
        ["logic.growing_seq"] = ("Regarde comment l'écart grandit à chaque étape.", "Watch how the gap grows at every step.", "لاحظ كيف يكبر الفرق في كل خطوة."),
        ["logic.squares"] = ("Essaie 1×1, 2×2, 3×3… et cherche le suivant.", "Try 1×1, 2×2, 3×3… and find the next one.", "جرّب 1×1 و2×2 و3×3… وابحث عن التالي."),
        ["logic.alternating"] = ("Regarde un nombre sur deux : on monte, puis on descend.", "Look at every other number: it goes up, then down.", "انظر إلى الأعداد بالتناوب: نصعد ثم ننزل."),
        ["sci.animals"] = ("Imagine l'animal : où vit-il, que mange-t-il, comment bouge-t-il ?", "Picture the animal: where does it live, what does it eat, how does it move?", "تخيّل الحيوان: أين يعيش؟ ماذا يأكل؟ كيف يتحرك؟"),
        ["sci.body"] = ("Pense à ton propre corps : à quoi sert chaque partie ?", "Think about your own body: what does each part do?", "فكّر في جسمك: ما وظيفة كل جزء؟"),
        ["sci.nature"] = ("Pense à ce qui se passe à la cuisine ou au jardin.", "Think about what happens in the kitchen or the garden.", "فكّر فيما يحدث في المطبخ أو في الحديقة."),
        ["sci.space"] = ("Imagine un voyage en fusée depuis le Soleil vers les planètes.", "Imagine a rocket trip from the Sun out to the planets.", "تخيّل رحلة بالصاروخ من الشمس نحو الكواكب."),
        ["sci.time"] = ("Pense au calendrier accroché dans ta classe.", "Think about the calendar on your classroom wall.", "فكّر في التقويم المعلّق في قسمك.")
    };

    private static readonly Dictionary<Subject, (string Fr, string En, string Ar)> BySubject = new()
    {
        [Subject.Math] = ("Relis le calcul doucement et vérifie avec tes doigts.", "Read the sum slowly and check with your fingers.", "اقرأ العملية ببطء وتحقق بأصابعك."),
        [Subject.Language] = ("Lis chaque réponse à voix haute : laquelle sonne juste ?", "Read each answer out loud: which one sounds right?", "اقرأ كل إجابة بصوت عالٍ: أيّها تبدو صحيحة؟"),
        [Subject.Logic] = ("Cherche la règle qui relie les éléments entre eux.", "Look for the rule that links the items together.", "ابحث عن القاعدة التي تربط العناصر ببعضها."),
        [Subject.Science] = ("Élimine d'abord les réponses impossibles.", "First rule out the answers that cannot be true.", "استبعد أولًا الإجابات المستحيلة.")
    };

    public Task<string?> GetHintAsync(HintContext context, CancellationToken ct)
    {
        (string Fr, string En, string Ar) texts = BySkill.TryGetValue(context.SkillCode, out var bySkill)
            ? bySkill
            : BySubject.TryGetValue(context.Subject, out var bySubject)
                ? bySubject
                : ("Relis la question tranquillement.", "Read the question again calmly.", "اقرأ السؤال مرة أخرى بهدوء.");

        var text = context.Language switch
        {
            GameLanguage.English => texts.En,
            GameLanguage.Arabic => texts.Ar,
            _ => texts.Fr
        };
        return Task.FromResult<string?>(text);
    }

    internal static IEnumerable<string> AllTexts() =>
        BySkill.Values.Concat(BySubject.Values).SelectMany(t => new[] { t.Fr, t.En, t.Ar });

    internal static IReadOnlyCollection<string> CoveredSkills => BySkill.Keys;
}
