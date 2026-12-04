using EduQuest.Contracts;

namespace EduQuest.Web.Services;

/// <summary>
/// Lightweight FR/EN/AR localisation (Arabic switches the document to right-to-left). Parent screens use the parent's preferred language,
/// the game screen switches to the child's language.
/// </summary>
public sealed class Localizer(BrowserStorage storage)
{
    private const string StorageKey = "eduquest.lang";

    public Lang PreferredLang { get; private set; } = Lang.Fr;
    public Lang Lang { get; private set; } = Lang.Fr;

    public event Action? Changed;

    public async Task LoadAsync()
    {
        PreferredLang = await storage.GetAsync(StorageKey) switch { "En" => Lang.En, "Ar" => Lang.Ar, _ => Lang.Fr };
        Lang = PreferredLang;
    }

    public async Task SetPreferredAsync(Lang lang)
    {
        PreferredLang = Lang = lang;
        await storage.SetAsync(StorageKey, lang.ToString());
        Changed?.Invoke();
    }

    public void UsePreferred() => Use(PreferredLang);

    public void Use(Lang lang)
    {
        if (Lang == lang) return;
        Lang = lang;
        Changed?.Invoke();
    }

    /// <summary>Reading direction of the current language (Arabic is right-to-left).</summary>
    public string Dir => Lang == Lang.Ar ? "rtl" : "ltr";

    public string this[string key] =>
        Texts.TryGetValue(key, out var t)
            ? Lang switch { Lang.En => t.En, Lang.Ar => t.Ar, _ => t.Fr }
            : key;

    public string F(string key, params object[] args) => string.Format(this[key], args);

    public string Subject(SubjectKind s) => this[$"subject_{s.ToString().ToLowerInvariant()}"];

    public string Slot(SlotKind s) => this[$"slot_{s.ToString().ToLowerInvariant()}"];

    /// <summary>Friendly, child-appropriate message for an API error.</summary>
    public string Error(ApiException ex) => ex.Code switch
    {
        "shop.not_enough_coins" => this["err_coins"],
        "shop.level_too_low" => this["err_level"],
        "shop.already_owned" => this["err_owned"],
        "world.zone_locked" => this["err_zone_locked"],
        "world.station_locked" => this["err_station_locked"],
        "daily.already_claimed" => this["err_chest"],
        "player.playtime_exceeded" => this["playtime_over_text"],
        "player.too_many_profiles" => this["err_profiles"],
        "account.email_taken" => this["err_email_taken"],
        "auth.unauthorized" => this["err_login"],
        "validation.failed" => ex.Message.Contains("assword", StringComparison.Ordinal) ? this["err_password"] : this["err_validation"],
        "network" => this["err_network"],
        "auth.forbidden" or "account.forbidden" => this["err_forbidden"],
        "classroom.too_many" => this["err_classrooms"],
        "challenge.hint_used" => this["hint_used"],
        _ => string.IsNullOrWhiteSpace(ex.Message) ? this["err_generic"] : ex.Message
    };

    internal static readonly Dictionary<string, (string Fr, string En, string Ar)> Texts = new()
    {
        // ---- general
        ["app_title"] = ("EduQuest Island", "EduQuest Island", "جزيرة إديوكويست"),
        ["tagline"] = ("L'île où l'on apprend en s'amusant !", "The island where learning is an adventure!", "الجزيرة التي نتعلّم فيها ونحن نلعب!"),
        ["loading"] = ("Chargement…", "Loading…", "جارٍ التحميل…"),
        ["cancel"] = ("Annuler", "Cancel", "إلغاء"),
        ["close"] = ("Fermer", "Close", "إغلاق"),
        ["save"] = ("Enregistrer", "Save", "حفظ"),
        ["back"] = ("Retour", "Back", "رجوع"),
        ["level"] = ("Niveau", "Level", "المستوى"),
        ["level_n"] = ("Niveau {0}", "Level {0}", "المستوى {0}"),
        ["coins"] = ("pièces", "coins", "قطع نقدية"),
        ["stars"] = ("étoiles", "stars", "نجوم"),
        ["years"] = ("ans", "years old", "سنوات"),
        ["minutes"] = ("min", "min", "دقيقة"),

        // ---- auth
        ["login"] = ("Connexion", "Sign in", "تسجيل الدخول"),
        ["register"] = ("Créer un compte", "Create account", "إنشاء حساب"),
        ["email"] = ("E-mail du parent", "Parent e-mail", "البريد الإلكتروني للوليّ"),
        ["password"] = ("Mot de passe", "Password", "كلمة المرور"),
        ["parent_name"] = ("Nom de la famille", "Family name", "اسم العائلة"),
        ["password_hint"] = ("8 caractères minimum, avec lettres et chiffres.", "At least 8 characters with letters and digits.", "8 أحرف على الأقل، مع حروف وأرقام."),
        ["try_demo"] = ("🎮 Essayer avec la famille démo", "🎮 Try the demo family", "🎮 جرّب مع العائلة التجريبية"),
        ["for_parents"] = ("Un compte parent protège les profils des enfants.", "A parent account protects the children's profiles.", "حساب الوليّ يحمي ملفات الأطفال."),
        ["feature_1"] = ("🏝️ Une île 3D à explorer", "🏝️ A 3D island to explore", "🏝️ جزيرة ثلاثية الأبعاد للاستكشاف"),
        ["feature_2"] = ("🧮 Maths, lecture, logique et sciences", "🧮 Maths, reading, logic and science", "🧮 رياضيات وقراءة ومنطق وعلوم"),
        ["feature_3"] = ("🎁 Pièces, trophées et accessoires", "🎁 Coins, trophies and accessories", "🎁 قطع نقدية وكؤوس وإكسسوارات"),
        ["feature_4"] = ("👨‍👩‍👧 Contrôle parental et suivi des progrès", "👨‍👩‍👧 Parental controls and progress tracking", "👨‍👩‍👧 رقابة أبوية ومتابعة التقدّم"),

        // ---- profiles
        ["who_plays"] = ("Qui joue aujourd'hui ?", "Who is playing today?", "من يلعب اليوم؟"),
        ["add_child"] = ("Ajouter un enfant", "Add a child", "إضافة طفل"),
        ["child_name"] = ("Prénom", "First name", "الاسم"),
        ["age"] = ("Âge", "Age", "العمر"),
        ["language"] = ("Langue", "Language", "اللغة"),
        ["color"] = ("Couleur préférée", "Favourite colour", "اللون المفضّل"),
        ["create"] = ("Créer le profil", "Create profile", "إنشاء الملف"),
        ["play"] = ("Jouer", "Play", "العب"),
        ["parents_area"] = ("Espace parents", "Parents' area", "فضاء الأولياء"),
        ["logout"] = ("Déconnexion", "Sign out", "خروج"),
        ["no_profiles"] = ("Aucun profil pour l'instant. Ajoute le premier explorateur !", "No profiles yet. Add the first explorer!", "لا توجد ملفات بعد. أضِف أوّل مستكشف!"),

        // ---- parental gate
        ["gate_title"] = ("Réservé aux parents", "Grown-ups only", "للكبار فقط"),
        ["gate_question"] = ("Pour continuer, résous ce calcul :", "To continue, solve this:", "للمتابعة، احسب العملية التالية:"),
        ["gate_validate"] = ("Valider", "Confirm", "تأكيد"),
        ["gate_wrong"] = ("Ce n'est pas la bonne réponse.", "That's not the right answer.", "هذه ليست الإجابة الصحيحة."),

        // ---- game / HUD
        ["loading_world"] = ("L'île se prépare…", "The island is getting ready…", "الجزيرة تستعدّ…"),
        ["welcome"] = ("Bienvenue sur l'île, {0} !", "Welcome to the island, {0}!", "مرحبًا بك في الجزيرة يا {0}!"),
        ["shop"] = ("Boutique", "Shop", "المتجر"),
        ["trophies"] = ("Trophées", "Trophies", "الكؤوس"),
        ["map"] = ("Carte", "Map", "الخريطة"),
        ["chest"] = ("Coffre", "Chest", "الصندوق"),
        ["help"] = ("Aide", "Help", "مساعدة"),
        ["quit"] = ("Quitter", "Exit", "خروج"),
        ["sound"] = ("Son", "Sound", "الصوت"),
        ["play_station"] = ("▶ Jouer à la station {0}", "▶ Play station {0}", "▶ العب في المحطة {0}"),
        ["station_locked"] = ("🔒 Termine d'abord la station précédente", "🔒 Finish the previous station first", "🔒 أنهِ المحطة السابقة أولًا"),
        ["zone_locked"] = ("🔒 Atteins le niveau {0} pour ouvrir {1} !", "🔒 Reach level {0} to open {1}!", "🔒 بلِّغ المستوى {0} لفتح {1}!"),
        ["coin_collected"] = ("+{0} pièces ! ({1}/{2} aujourd'hui)", "+{0} coins! ({1}/{2} today)", "+{0} قطع! ({1}/{2} اليوم)"),
        ["chest_opened"] = ("Coffre ouvert : +{0} pièces ! Série de {1} jour(s) 🔥", "Chest opened: +{0} coins! {1}-day streak 🔥", "فُتح الصندوق: +{0} قطع! سلسلة {1} يوم 🔥"),
        ["playtime_over_title"] = ("C'est l'heure de la pause !", "Time for a break!", "حان وقت الاستراحة!"),
        ["playtime_over_text"] = ("Tu as bien joué aujourd'hui. Reviens demain pour de nouvelles aventures !", "You played great today. Come back tomorrow for new adventures!", "لعبت جيّدًا اليوم. عُد غدًا لمغامرات جديدة!"),
        ["back_profiles"] = ("Retour aux profils", "Back to profiles", "العودة إلى الملفات"),
        ["help_title"] = ("Comment jouer ?", "How to play?", "كيف ألعب؟"),
        ["help_move"] = ("Se déplacer : flèches ou Z Q S D (W A S D) — joystick sur tablette", "Move: arrow keys or W A S D — joystick on tablets", "التنقّل: الأسهم أو W A S D — عصا التحكّم على اللوحي"),
        ["help_run"] = ("Courir : Maj — Sauter : Espace", "Run: Shift — Jump: Space", "الجري: Shift — القفز: المسافة"),
        ["help_camera"] = ("Tourner la caméra : glisser avec la souris ou le doigt — Zoom : molette", "Rotate the camera: drag with the mouse or finger — Zoom: mouse wheel", "تدوير الكاميرا: اسحب بالفأرة أو بالإصبع — التكبير: عجلة الفأرة"),
        ["help_play"] = ("Approche-toi d'un cristal brillant et appuie sur E ou sur le bouton Jouer", "Walk up to a glowing crystal and press E or the Play button", "اقترب من بلّورة لامعة واضغط E أو زر العب"),
        ["help_goal"] = ("Toutes les zones sont ouvertes : alterne les matières ! Chaque zone donne une clé de cristal à la station 3, et les 4 clés ouvrent le château. Suis le faisceau lumineux 💡 pour savoir où aller.", "Every zone is open: switch subjects! Each zone gives a crystal key at station 3, and the 4 keys open the castle. Follow the light beam 💡 to know where to go.", "كل المناطق مفتوحة: نوِّع المواد! كل منطقة تمنح مفتاحًا بلّوريًا في المحطة 3، والمفاتيح الأربعة تفتح القلعة. اتبع شعاع الضوء 💡 لتعرف إلى أين تذهب."),
        ["quest_progress"] = ("Tour de l'île : {0}/{1}", "Island tour: {0}/{1}", "جولة الجزيرة: {0}/{1}"),
        ["quest_hint"] = ("Joue 3 matières différentes aujourd'hui pour gagner un bonus", "Play 3 different subjects today to earn a bonus", "العب 3 مواد مختلفة اليوم لتربح مكافأة"),
        ["quest_done"] = ("Tour de l'île réussi : 3 matières aujourd'hui, +30 pièces !", "Island tour complete: 3 subjects today, +30 coins!", "نجحت جولة الجزيرة: 3 مواد اليوم، +30 قطعة!"),
        ["keys_progress"] = ("Clés : {0}/{1}", "Keys: {0}/{1}", "المفاتيح: {0}/{1}"),
        ["key_earned"] = ("Clé de cristal gagnée ! ({0}/4) Rassemble les 4 clés pour ouvrir le château.", "Crystal key earned! ({0}/4) Collect all 4 keys to open the castle.", "ربحت مفتاحًا بلّوريًا! ({0}/4) اجمع المفاتيح الأربعة لفتح القلعة."),
        ["zone_locked_keys"] = ("🗝️ {0} s'ouvre avec 4 clés de cristal (tu en as {1}/{2}). Gagne-les dans les autres zones !", "🗝️ {0} opens with 4 crystal keys (you have {1}/{2}). Earn them in the other zones!", "🗝️ {0} تُفتح بـ4 مفاتيح بلّورية (لديك {1}/{2}). اربحها في المناطق الأخرى!"),
        ["guide_next"] = ("Conseil : {0}, station {1}", "Tip: {0}, station {1}", "نصيحة: {0}، المحطة {1}"),
        ["review_badge"] = ("Révision : {0}", "Review: {0}", "مراجعة: {0}"),
        ["daily_limit_info"] = ("Temps de jeu : {0}/{1} min", "Playtime: {0}/{1} min", "وقت اللعب: {0}/{1} دقيقة"),

        // ---- challenge
        ["question_x_of_y"] = ("Question {0} / {1}", "Question {0} / {1}", "السؤال {0} / {1}"),
        ["listen"] = ("🔊 Écouter", "🔊 Listen", "🔊 استمع"),
        ["correct_1"] = ("Bravo ! 🎉", "Well done! 🎉", "أحسنت! 🎉"),
        ["correct_2"] = ("Super ! ⭐", "Awesome! ⭐", "رائع! ⭐"),
        ["correct_3"] = ("Génial ! 🚀", "Brilliant! 🚀", "مذهل! 🚀"),
        ["wrong"] = ("Pas tout à fait… 💪", "Not quite… 💪", "ليس تمامًا… 💪"),
        ["continue"] = ("Continuer ➜", "Continue ➜", "متابعة ➜"),
        ["see_results"] = ("Voir mes récompenses 🎁", "See my rewards 🎁", "اكتشف مكافآتي 🎁"),
        ["result_3"] = ("Parfait ! Tu es un champion !", "Perfect! You're a champion!", "ممتاز! أنت بطل!"),
        ["result_2"] = ("Très bien joué !", "Great job!", "أحسنت اللعب!"),
        ["result_1"] = ("Bien ! Tu peux encore t'améliorer.", "Good! You can do even better.", "جيّد! يمكنك أن تتحسّن أكثر."),
        ["result_0"] = ("Continue d'essayer, tu vas y arriver !", "Keep trying, you'll get there!", "واصل المحاولة، ستنجح!"),
        ["score"] = ("{0} bonne(s) réponse(s) sur {1}", "{0} correct answer(s) out of {1}", "{0} إجابة صحيحة من {1}"),
        ["coins_earned"] = ("pièces gagnées", "coins earned", "قطع مكتسبة"),
        ["xp_earned"] = ("points d'expérience", "experience points", "نقاط خبرة"),
        ["bonus"] = ("bonus", "bonus", "مكافأة"),
        ["level_up"] = ("Niveau {0} atteint ! 🎊", "Level {0} reached! 🎊", "بلغت المستوى {0}! 🎊"),
        ["new_trophy"] = ("Nouveau trophée", "New trophy", "كأس جديدة"),
        ["zone_unlocked"] = ("Nouvelle zone ouverte : {0} !", "New zone unlocked: {0}!", "منطقة جديدة مفتوحة: {0}!"),
        ["back_island"] = ("Retour sur l'île 🏝️", "Back to the island 🏝️", "العودة إلى الجزيرة 🏝️"),
        ["difficulty"] = ("Difficulté", "Difficulty", "الصعوبة"),

        // ---- shop
        ["shop_title"] = ("Boutique de l'île", "Island shop", "متجر الجزيرة"),
        ["all"] = ("Tout", "All", "الكل"),
        ["slot_head"] = ("Chapeaux", "Hats", "قبّعات"),
        ["slot_back"] = ("Dos", "Back", "الظهر"),
        ["slot_pet"] = ("Compagnons", "Pets", "رفاق"),
        ["slot_outfit"] = ("Tenues", "Outfits", "ملابس"),
        ["slot_trail"] = ("Traînées", "Trails", "آثار"),
        ["buy"] = ("Acheter", "Buy", "شراء"),
        ["equip"] = ("Porter", "Wear", "ارتداء"),
        ["unequip"] = ("Enlever", "Remove", "نزع"),
        ["equipped"] = ("Porté ✓", "Worn ✓", "مُرتدى ✓"),
        ["bought"] = ("Tu as acheté : {0} !", "You bought: {0}!", "اشتريت: {0}!"),
        ["rarity_common"] = ("Commun", "Common", "عادي"),
        ["rarity_rare"] = ("Rare", "Rare", "نادر"),
        ["rarity_epic"] = ("Épique", "Epic", "ملحمي"),
        ["rarity_legendary"] = ("Légendaire", "Legendary", "أسطوري"),

        // ---- trophies & map
        ["trophies_title"] = ("Mes trophées", "My trophies", "كؤوسي"),
        ["unlocked_count"] = ("{0} / {1} débloqués", "{0} / {1} unlocked", "{0} / {1} مفتوحة"),
        ["map_title"] = ("Carte de l'île", "Island map", "خريطة الجزيرة"),
        ["teleport"] = ("Y aller", "Go there", "اذهب إلى هناك"),

        // ---- parent dashboard
        ["dashboard_title"] = ("Tableau de bord parents", "Parent dashboard", "لوحة متابعة الأولياء"),
        ["accuracy"] = ("Réussite", "Accuracy", "نسبة النجاح"),
        ["sessions"] = ("Défis terminés", "Challenges completed", "تحدّيات منجزة"),
        ["playtime_today"] = ("Temps de jeu aujourd'hui", "Playtime today", "وقت اللعب اليوم"),
        ["streak"] = ("Série", "Streak", "السلسلة"),
        ["by_subject"] = ("Par matière", "By subject", "حسب المادة"),
        ["current_difficulty"] = ("difficulté {0}/10", "difficulty {0}/10", "الصعوبة {0}/10"),
        ["recent_sessions"] = ("Derniers défis", "Recent challenges", "آخر التحدّيات"),
        ["no_sessions"] = ("Aucun défi terminé pour le moment.", "No challenge completed yet.", "لا يوجد تحدٍّ منجز بعد."),
        ["settings"] = ("Réglages", "Settings", "الإعدادات"),
        ["difficulty_mode"] = ("Ajustement de difficulté", "Difficulty adjustment", "تعديل الصعوبة"),
        ["easier"] = ("Plus facile", "Easier", "أسهل"),
        ["normal"] = ("Normal (selon l'âge)", "Normal (age-based)", "عادي (حسب العمر)"),
        ["harder"] = ("Plus difficile", "Harder", "أصعب"),
        ["daily_limit"] = ("Limite de temps par jour", "Daily time limit", "الحدّ اليومي للعب"),
        ["unlimited"] = ("Illimité", "Unlimited", "بلا حدّ"),
        ["saved"] = ("Réglages enregistrés", "Settings saved", "تم حفظ الإعدادات"),
        ["delete_profile"] = ("Supprimer le profil", "Delete profile", "حذف الملف"),
        ["confirm_delete"] = ("Supprimer définitivement {0} et toute sa progression ?", "Permanently delete {0} and all progress?", "حذف {0} نهائيًا مع كل تقدّمه؟"),
        ["age_hint"] = ("L'âge règle automatiquement la difficulté (4 à 12 ans). La difficulté s'adapte ensuite aux résultats.", "Age sets the starting difficulty (4 to 12). It then adapts to results.", "العمر يحدّد الصعوبة الأولى (من 4 إلى 12 سنة)، ثم تتكيّف مع النتائج."),
        ["date"] = ("Date", "Date", "التاريخ"),
        ["zone"] = ("Zone", "Zone", "المنطقة"),
        ["result"] = ("Résultat", "Result", "النتيجة"),

        // ---- subjects
        ["subject_math"] = ("Maths", "Maths", "رياضيات"),
        ["subject_language"] = ("Lecture", "Reading", "قراءة"),
        ["subject_logic"] = ("Logique", "Logic", "منطق"),
        ["subject_science"] = ("Sciences", "Science", "علوم"),
        ["subject_mixed"] = ("Tout mélangé", "Mixed", "مزيج"),

        // ---- errors
        ["err_coins"] = ("Pas assez de pièces… Joue encore un peu ! 🪙", "Not enough coins… play a bit more! 🪙", "القطع غير كافية… العب قليلًا بعد! 🪙"),
        ["err_level"] = ("Il faut un niveau plus élevé pour cet objet.", "You need a higher level for this item.", "تحتاج مستوى أعلى لهذا الغرض."),
        ["err_owned"] = ("Tu possèdes déjà cet objet.", "You already own this item.", "تملك هذا الغرض من قبل."),
        ["err_zone_locked"] = ("Cette zone est encore fermée.", "This zone is still locked.", "هذه المنطقة ما زالت مغلقة."),
        ["err_station_locked"] = ("Termine d'abord la station précédente.", "Finish the previous station first.", "أنهِ المحطة السابقة أولًا."),
        ["err_chest"] = ("Le coffre a déjà été ouvert aujourd'hui. Reviens demain !", "The chest was already opened today. Come back tomorrow!", "فُتح الصندوق اليوم. عُد غدًا!"),
        ["err_profiles"] = ("Nombre maximum de profils atteint.", "Maximum number of profiles reached.", "بلغت العدد الأقصى للملفات."),
        ["err_email_taken"] = ("Un compte existe déjà avec cet e-mail.", "An account already exists with this e-mail.", "يوجد حساب بهذا البريد."),
        ["err_login"] = ("E-mail ou mot de passe incorrect.", "Wrong e-mail or password.", "البريد أو كلمة المرور غير صحيحة."),
        ["err_password"] = ("Mot de passe trop faible : 8 caractères avec lettres et chiffres.", "Password too weak: 8 characters with letters and digits.", "كلمة مرور ضعيفة: 8 أحرف مع حروف وأرقام."),
        ["err_validation"] = ("Vérifie les informations saisies.", "Please check the information you entered.", "تحقّق من المعلومات المُدخلة."),
        ["err_network"] = ("Impossible de joindre le serveur.", "Cannot reach the server.", "تعذّر الاتصال بالخادم."),
        ["err_generic"] = ("Oups, une erreur est survenue.", "Oops, something went wrong.", "عفوًا، حدث خطأ."),

        // ---- v2: teacher mode, question bank, GDPR, hints, live, accessibility, duo
        ["confirm"] = ("Confirmer", "Confirm", "تأكيد"),
        ["refresh"] = ("Actualiser", "Refresh", "تحديث"),
        ["remove"] = ("Retirer", "Remove", "إزالة"),
        ["edit"] = ("Modifier", "Edit", "تعديل"),
        ["search"] = ("Rechercher", "Search", "بحث"),
        ["today"] = ("Aujourd'hui", "Today", "اليوم"),
        ["go"] = ("C'est parti !", "Let's go!", "هيّا بنا!"),
        ["title"] = ("Titre", "Title", "العنوان"),
        ["subject"] = ("Matière", "Subject", "المادة"),
        ["skill"] = ("Compétence", "Skill", "المهارة"),
        ["nav_teacher"] = ("Espace enseignant", "Teacher area", "فضاء المعلّم"),
        ["nav_admin"] = ("Banque de questions", "Question bank", "بنك الأسئلة"),
        ["nav_privacy"] = ("Compte & données", "Account & data", "الحساب والبيانات"),
        ["nav_duo"] = ("Mode duo", "Duo mode", "وضع الثنائي"),
        ["i_am"] = ("Je suis", "I am", "أنا"),
        ["kind_parent"] = ("Parent", "Parent", "وليّ أمر"),
        ["kind_teacher"] = ("Enseignant·e", "Teacher", "معلّم(ة)"),
        ["kind_admin"] = ("Administrateur", "Administrator", "مشرف"),
        ["teacher_name"] = ("Nom affiché (ex. Mme Martin)", "Display name (e.g. Mrs Smith)", "الاسم الظاهر (مثال: الأستاذة سلمى)"),
        ["try_teacher"] = ("🍎 Essayer le compte enseignant", "🍎 Try the teacher account", "🍎 جرّب حساب المعلّم"),
        ["hint"] = ("💡 Indice", "💡 Hint", "💡 تلميح"),
        ["hint_loading"] = ("💡 …", "💡 …", "💡 …"),
        ["hint_used"] = ("Tu as déjà eu un indice pour cette question.", "You already had a hint for this question.", "حصلت على تلميح لهذا السؤال من قبل."),
        ["keyboard_tip"] = ("Astuce : touches 1 à 4 pour répondre, H pour un indice, Entrée pour continuer.", "Tip: keys 1–4 to answer, H for a hint, Enter to continue.", "نصيحة: المفاتيح 1 إلى 4 للإجابة، H للتلميح، Enter للمتابعة."),
        ["reviews_due"] = ("{0} révision(s)", "{0} review(s)", "{0} مراجعة"),
        ["reviews_tip"] = ("Des questions déjà vues reviennent au bon moment pour ne pas les oublier.", "Questions you've seen come back at the right time so you don't forget them.", "أسئلة رأيتها تعود في الوقت المناسب حتى لا تنساها."),
        ["due_on"] = ("Pour le {0}", "Due {0}", "قبل {0}"),
        ["reviews_today"] = ("Révisions du jour", "Reviews today", "مراجعات اليوم"),
        ["hints_used"] = ("Indices utilisés", "Hints used", "تلميحات مستعملة"),
        ["skills_title"] = ("Compétences", "Skills", "المهارات"),
        ["no_skills"] = ("Les compétences apparaîtront après les premiers défis.", "Skills will appear after the first challenges.", "ستظهر المهارات بعد التحدّيات الأولى."),
        ["skills_help"] = ("Maîtrise estimée (modèle Elo) : probabilité de réussir une question au niveau actuel.", "Estimated mastery (Elo model): chance of succeeding at the current level.", "الإتقان المقدَّر (نموذج إيلو): احتمال النجاح في المستوى الحالي."),
        ["skill_tooltip"] = ("{0} essais · {1} % de réussite", "{0} attempts · {1}% correct", "{0} محاولات · {1}٪ نجاح"),
        ["mastery_mastered"] = ("Maîtrisé", "Mastered", "متقَن"),
        ["mastery_progress"] = ("En progrès", "In progress", "في تقدّم"),
        ["mastery_struggling"] = ("À renforcer", "Needs practice", "يحتاج تدريبًا"),
        ["review_queue"] = ("Révisions espacées", "Spaced reviews", "المراجعات المتباعدة"),
        ["review_help"] = ("Méthode Leitner : chaque réussite repousse la révision (1, 3, 7, 14, 30 jours), une erreur la ramène à demain.", "Leitner method: each success pushes the review further (1, 3, 7, 14, 30 days), a mistake brings it back to tomorrow.", "طريقة لايتنر: كل نجاح يؤجّل المراجعة (1، 3، 7، 14، 30 يومًا)، والخطأ يعيدها إلى الغد."),
        ["no_reviews"] = ("Aucune révision programmée : bravo !", "No review scheduled: well done!", "لا توجد مراجعات مبرمجة: أحسنت!"),
        ["box"] = ("Boîte", "Box", "الصندوق"),
        ["box_n"] = ("Boîte {0} sur 5", "Box {0} of 5", "الصندوق {0} من 5"),
        ["next_review"] = ("Prochaine révision", "Next review", "المراجعة القادمة"),
        ["accessibility"] = ("Accessibilité", "Accessibility", "إمكانية الوصول"),
        ["a11y_font"] = ("Police adaptée à la dyslexie", "Dyslexia-friendly font", "خطّ ملائم لعسر القراءة"),
        ["a11y_contrast"] = ("Contraste élevé", "High contrast", "تباين عالٍ"),
        ["a11y_motion"] = ("Réduire les animations", "Reduce motion", "تقليل الحركة"),
        ["a11y_large"] = ("Texte agrandi", "Larger text", "نص أكبر"),
        ["live_title"] = ("En direct", "Live", "مباشر"),
        ["live_on"] = ("Connecté en temps réel", "Connected in real time", "متّصل مباشرة"),
        ["live_off"] = ("Temps réel indisponible", "Real time unavailable", "البثّ المباشر غير متاح"),
        ["live_empty"] = ("Les exploits de vos enfants apparaîtront ici en temps réel.", "Your children's achievements will appear here in real time.", "ستظهر إنجازات أطفالك هنا مباشرة."),
        ["live_empty_class"] = ("L'activité de la classe apparaîtra ici en temps réel.", "Class activity will appear here in real time.", "سيظهر نشاط القسم هنا مباشرة."),
        ["live_challenge"] = ("{0} a terminé {1} : {2}/{3} {4}", "{0} finished {1}: {2}/{3} {4}", "أنهى {0} {1}: {2}/{3} {4}"),
        ["live_key"] = ("{0} a gagné la clé de cristal de {1} 🗝️", "{0} earned the crystal key of {1} 🗝️", "ربح {0} مفتاح {1} البلّوري 🗝️"),
        ["live_achievement"] = ("{0} a débloqué un trophée : {1} 🏆", "{0} unlocked a trophy: {1} 🏆", "فتح {0} كأسًا: {1} 🏆"),
        ["live_level"] = ("{0} passe au niveau {1} 🎊", "{0} reached level {1} 🎊", "بلغ {0} المستوى {1} 🎊"),
        ["live_quest"] = ("{0} a réussi le tour de l'île du jour 🧭", "{0} completed today's island tour 🧭", "أكمل {0} جولة الجزيرة اليوم 🧭"),
        ["live_playtime"] = ("{0} a atteint sa limite de temps ⏰", "{0} reached the time limit ⏰", "بلغ {0} حدّ الوقت ⏰"),
        ["teacher_title"] = ("Espace enseignant", "Teacher area", "فضاء المعلّم"),
        ["classes_title"] = ("Mes classes", "My classes", "أقسامي"),
        ["no_classes"] = ("Créez votre première classe pour commencer.", "Create your first class to get started.", "أنشئ قسمك الأوّل للبدء."),
        ["class_name"] = ("Nom de la classe", "Class name", "اسم القسم"),
        ["grade"] = ("Niveau (ex. CE2)", "Grade (e.g. Year 3)", "المستوى (مثال: السنة الثالثة)"),
        ["new_class"] = ("Nouvelle classe", "New class", "قسم جديد"),
        ["pick_class"] = ("Choisissez une classe à gauche.", "Pick a class on the left.", "اختر قسمًا من القائمة."),
        ["delete_class"] = ("Supprimer la classe", "Delete class", "حذف القسم"),
        ["students"] = ("Élèves", "Students", "التلاميذ"),
        ["avg_accuracy"] = ("Réussite moyenne", "Average accuracy", "متوسّط النجاح"),
        ["active_week"] = ("Actifs cette semaine", "Active this week", "نشطون هذا الأسبوع"),
        ["homework"] = ("Devoirs", "Homework", "الواجبات"),
        ["no_students"] = ("Aucun élève : ajoutez-les ci-dessous.", "No students yet: add them below.", "لا يوجد تلاميذ: أضِفهم أدناه."),
        ["skills_to_work"] = ("À retravailler", "To work on", "للتدعيم"),
        ["last_active"] = ("Dernière activité", "Last active", "آخر نشاط"),
        ["tablet_tip"] = ("▶ lance la partie d'un élève sur cet appareil (tablettes de classe).", "▶ starts a student's game on this device (class tablets).", "▶ يشغّل لعبة التلميذ على هذا الجهاز (لوحات القسم)."),
        ["add_students"] = ("Ajouter des élèves", "Add students", "إضافة تلاميذ"),
        ["student_names"] = ("Prénoms (un par ligne)", "First names (one per line)", "الأسماء (اسم في كل سطر)"),
        ["privacy_minimal"] = ("Seul le prénom est enregistré : ni e-mail ni mot de passe pour les enfants.", "Only first names are stored: no e-mail or password for children.", "يُحفظ الاسم فقط: لا بريد ولا كلمة مرور للأطفال."),
        ["students_added"] = ("{0} élève(s) ajouté(s)", "{0} student(s) added", "تمت إضافة {0} تلميذ"),
        ["target"] = ("Nombre de défis", "Number of challenges", "عدد التحدّيات"),
        ["target_n"] = ("{0} défis", "{0} challenges", "{0} تحدّيات"),
        ["due_date"] = ("À rendre le", "Due date", "تاريخ التسليم"),
        ["new_homework"] = ("Nouveau devoir", "New homework", "واجب جديد"),
        ["students_done"] = ("{0}/{1} élèves ont terminé", "{0}/{1} students done", "أنهى {0}/{1} تلميذًا"),
        ["bank_title"] = ("Banque de questions", "Question bank", "بنك الأسئلة"),
        ["new_question"] = ("Nouvelle question", "New question", "سؤال جديد"),
        ["import_csv"] = ("Importer un CSV", "Import CSV", "استيراد ملف CSV"),
        ["all_subjects"] = ("Toutes les matières", "All subjects", "كل المواد"),
        ["all_languages"] = ("Toutes les langues", "All languages", "كل اللغات"),
        ["results_n"] = ("{0} question(s)", "{0} question(s)", "{0} سؤال"),
        ["page_n"] = ("Page {0} / {1}", "Page {0} / {1}", "الصفحة {0} / {1}"),
        ["prompt"] = ("Énoncé", "Question", "نصّ السؤال"),
        ["answer"] = ("Bonne réponse", "Correct answer", "الإجابة الصحيحة"),
        ["wrong_n"] = ("Mauvaise réponse {0}", "Wrong answer {0}", "إجابة خاطئة {0}"),
        ["visual"] = ("Visuel (emoji)", "Visual (emoji)", "صورة (إيموجي)"),
        ["explanation"] = ("Explication", "Explanation", "الشرح"),
        ["active"] = ("Active", "Active", "مُفعّل"),
        ["min_diff"] = ("Difficulté min", "Min difficulty", "أدنى صعوبة"),
        ["max_diff"] = ("Difficulté max", "Max difficulty", "أقصى صعوبة"),
        ["import_help"] = ("Fichier CSV UTF-8, séparateur ; ou , — 1000 lignes max. Chaque ligne est validée ; les erreurs sont listées sans bloquer les autres.", "UTF-8 CSV file, ; or , separator — max 1000 rows. Each row is validated; errors are listed without blocking the others.", "ملف CSV بترميز UTF-8، الفاصل ; أو , — 1000 سطر كحدّ أقصى. يُتحقّق من كل سطر وتُعرض الأخطاء دون إيقاف البقية."),
        ["download_template"] = ("Télécharger un modèle", "Download a template", "تنزيل نموذج"),
        ["pick_file"] = ("Choisissez un fichier CSV.", "Choose a CSV file.", "اختر ملف CSV."),
        ["import_result"] = ("{0} question(s) importée(s), {1} rejetée(s)", "{0} question(s) imported, {1} rejected", "استُورد {0} سؤال، ورُفض {1}"),
        ["line_n"] = ("Ligne {0}", "Line {0}", "السطر {0}"),
        ["privacy_title"] = ("Compte & données personnelles", "Account & personal data", "الحساب والبيانات الشخصية"),
        ["privacy_fact_children"] = ("Les enfants n'ont ni e-mail ni mot de passe : seuls un prénom, un âge et la progression sont stockés.", "Children have no e-mail or password: only a first name, an age and progress are stored.", "ليس للأطفال بريد ولا كلمة مرور: يُحفظ الاسم والعمر والتقدّم فقط."),
        ["privacy_fact_ai"] = ("Le compagnon IA (s'il est activé) ne reçoit jamais le nom de l'enfant : seulement la question et la tranche d'âge.", "The AI companion (when enabled) never receives the child's name: only the question and age band.", "المرافق الذكي (إن فُعّل) لا يتلقّى اسم الطفل أبدًا: فقط السؤال والفئة العمرية."),
        ["privacy_fact_retention"] = ("L'historique détaillé des défis est supprimé automatiquement après 12 mois.", "Detailed challenge history is deleted automatically after 12 months.", "يُحذف السجلّ المفصّل للتحدّيات تلقائيًا بعد 12 شهرًا."),
        ["privacy_fact_cookies"] = ("Aucun cookie publicitaire ni traceur tiers.", "No advertising cookies or third-party trackers.", "لا ملفات تعريف إعلانية ولا متتبّعات خارجية."),
        ["export_data"] = ("Télécharger mes données", "Download my data", "تنزيل بياناتي"),
        ["export_help"] = ("Un fichier JSON avec tout ce qui est enregistré sur votre compte et vos enfants (droit d'accès et de portabilité).", "A JSON file with everything stored about your account and children (right of access and portability).", "ملف JSON يحتوي كل ما يُحفظ عن حسابك وأطفالك (حقّ الاطّلاع والنقل)."),
        ["delete_account"] = ("Supprimer mon compte", "Delete my account", "حذف حسابي"),
        ["delete_help"] = ("Suppression définitive du compte, des profils, des classes et de tout l'historique (droit à l'effacement).", "Permanent deletion of the account, profiles, classes and all history (right to erasure).", "حذف نهائي للحساب والملفات والأقسام وكل السجلّ (حقّ المحو)."),
        ["confirm_password"] = ("Confirmez votre mot de passe", "Confirm your password", "أكّد كلمة المرور"),
        ["delete_understood"] = ("Je comprends que c'est irréversible.", "I understand this cannot be undone.", "أفهم أنّ هذا لا يمكن التراجع عنه."),
        ["account_deleted"] = ("Compte supprimé. À bientôt !", "Account deleted. Goodbye!", "تم حذف الحساب. إلى اللقاء!"),
        ["duo_title"] = ("Mode duo", "Duo mode", "وضع الثنائي"),
        ["duo_intro"] = ("Deux explorateurs, un seul écran : chacun joue à son tour, à son propre niveau, et toutes les étoiles comptent pour l'équipe !", "Two explorers, one screen: each plays in turn, at their own level, and every star counts for the team!", "مستكشفان وشاشة واحدة: يلعب كلٌّ بدوره وفي مستواه، وكل النجوم تُحسب للفريق!"),
        ["player_n"] = ("Joueur {0}", "Player {0}", "اللاعب {0}"),
        ["rounds"] = ("Manches", "Rounds", "الجولات"),
        ["round_n"] = ("Manche {0} / {1}", "Round {0} / {1}", "الجولة {0} / {1}"),
        ["duo_start"] = ("Commencer le duo", "Start the duo", "ابدأ الثنائي"),
        ["duo_turn"] = ("Au tour de {0} !", "{0}'s turn!", "دور {0}!"),
        ["duo_next_station"] = ("Prochaine mission : {0}, station {1}", "Next mission: {0}, station {1}", "المهمّة القادمة: {0}، المحطة {1}"),
        ["duo_winner"] = ("Bravo l'équipe ! {0} ⭐ ensemble", "Well done, team! {0} ⭐ together", "أحسنتما! {0} ⭐ معًا"),
        ["play_again"] = ("Rejouer", "Play again", "العب مجدّدًا"),
        ["err_forbidden"] = ("Cet espace n'est pas accessible avec ce compte.", "This area is not available for this account.", "هذا الفضاء غير متاح لهذا الحساب."),
        ["err_classrooms"] = ("Nombre maximum de classes atteint.", "Maximum number of classes reached.", "بلغت العدد الأقصى للأقسام.")
    };
}
