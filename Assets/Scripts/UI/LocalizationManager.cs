using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameLanguage
{
    Persian = 0,
    English = 1
}

/// <summary>
/// Central manager for game localization (Persian / English).
/// Handles seamless collegiate dialogue translations and RTL/LTR switching.
/// </summary>
public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    public static event Action<GameLanguage> OnLanguageChanged;

    // Older builds also wrote GameLanguage during scene startup, so it cannot identify an override.
    private const string LanguageOverrideKey = "LanguageOverride";
    private const string MasoumiIntro = "سلام پسر خوب، اومدی اینجا مدرک بگیری؟ خیلیا اومدن ولی کمتر کسایی تونستن از این کلاس خارج بشن آیا مطمئنی می خوای که سر کلاس بشینی؟";
    private static GameLanguage _currentLanguage = GameLanguage.English;

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern int IsPreferredDeviceLanguagePersian();
#endif

    public static GameLanguage CurrentLanguage
    {
        get => _currentLanguage;
        set => SetLanguage(value);
    }

    public static bool IsRTL => _currentLanguage == GameLanguage.Persian;

    private static readonly Dictionary<string, string> _translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            new GameObject("LocalizationManager").AddComponent<LocalizationManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _currentLanguage = GetInitialLanguage();
        InitializeDictionary();
    }

    private static GameLanguage GetInitialLanguage()
    {
        int saved = PlayerPrefs.GetInt(LanguageOverrideKey, -1);
        if (saved == (int)GameLanguage.Persian || saved == (int)GameLanguage.English)
            return (GameLanguage)saved;

#if UNITY_ANDROID && !UNITY_EDITOR
        using var localeClass = new AndroidJavaClass("java.util.Locale");
        using var locale = localeClass.CallStatic<AndroidJavaObject>("getDefault");
        bool isPersian = locale.Call<string>("getLanguage") == "fa";
#elif UNITY_IOS && !UNITY_EDITOR
        bool isPersian = IsPreferredDeviceLanguagePersian() != 0;
#else
        bool isPersian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa";
#endif
        return isPersian ? GameLanguage.Persian : GameLanguage.English;
    }

    private void Update()
    {
        // Shortcut: Press F3 to instantly toggle language in real-time during gameplay
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
        {
            ToggleLanguage();
            Debug.Log($"[LocalizationManager] Language switched to: {CurrentLanguage}");
        }
    }

    public static void SetLanguage(GameLanguage lang)
    {
        if (_currentLanguage == lang) return;

        _currentLanguage = lang;
        PlayerPrefs.SetInt(LanguageOverrideKey, (int)lang);
        PlayerPrefs.Save();

        OnLanguageChanged?.Invoke(_currentLanguage);
    }

    public static void ToggleLanguage()
    {
        SetLanguage(_currentLanguage == GameLanguage.Persian ? GameLanguage.English : GameLanguage.Persian);
    }

    /// <summary>
    /// Translates raw Persian dialogue or text key into collegiate English if English is selected.
    /// Also adapts dialogue that addresses the selected character.
    /// </summary>
    public static string Translate(string rawText)
    {
        if (string.IsNullOrEmpty(rawText)) return "";
        if (NormalizeKey(rawText) == MasoumiIntro)
        {
            bool isBoy = SelectionPlayer.instance != null && SelectionPlayer.instance.PlayerID == 1;
            if (IsRTL)
                return isBoy ? rawText : rawText.Replace("پسر خوب", "دختر خوب");

            string greeting = isBoy ? "goodboy" : "good girl";
            return $"Well, {greeting}, have you come for your certificate? Plenty of students have come in here, but very few have made it out of this class. Are you sure you want to sit in?";
        }

        if (_currentLanguage == GameLanguage.Persian) return rawText;

        string normalized = NormalizeKey(rawText);

        if (_translations.TryGetValue(normalized, out string translated))
        {
            return translated;
        }

        // Fuzzy fallback for multiline sentences or substring matches
        foreach (var pair in _translations)
        {
            if (pair.Key.Length > 10 && (normalized.Contains(pair.Key) || pair.Key.Contains(normalized)))
            {
                return pair.Value;
            }
        }

        return rawText;
    }

    public static string Get(string key, string fallback = "")
    {
        if (_currentLanguage == GameLanguage.Persian)
        {
            return !string.IsNullOrEmpty(fallback) ? fallback : key;
        }

        string normalized = NormalizeKey(key);
        if (_translations.TryGetValue(normalized, out string val))
        {
            return val;
        }

        return !string.IsNullOrEmpty(fallback) ? fallback : key;
    }

    public static string NormalizeKey(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string cleaned = text.Replace("\r", "")
                             .Replace("\n", " ")
                             .Replace("ي", "ی")
                             .Replace("ك", "ک")
                             .Replace("۰", "0")
                             .Replace("۱", "1")
                             .Replace("۲", "2")
                             .Replace("۳", "3")
                             .Replace("۴", "4")
                             .Replace("۵", "5")
                             .Replace("۶", "6")
                             .Replace("۷", "7")
                             .Replace("۸", "8")
                             .Replace("۹", "9");

        // Collapse whitespace
        while (cleaned.Contains("  "))
        {
            cleaned = cleaned.Replace("  ", " ");
        }

        return cleaned.Trim();
    }

    private static void Add(string persianKey, string englishTranslation)
    {
        string norm = NormalizeKey(persianKey);
        if (!_translations.ContainsKey(norm))
        {
            _translations.Add(norm, englishTranslation);
        }
    }

    private static void InitializeDictionary()
    {
        if (_translations.Count > 0) return;

        // ==========================================
        // 1. Task Names & Core Objectives
        // ==========================================
        Add("برو به آموزش", "Go to Education Office");
        Add("برو پیش استاد مظاهری", "Go see Prof. Mazaheri");
        Add("برو پیش استاد ملک", "Go see Prof. Malek");
        Add("برو پیش استاد شکفته", "Go see Prof. Shekofteh");
        Add("برو پیش استاد علی‌اکبری", "Go see Prof. Ali Akbari");
        Add("برو پیش استاد علی اکبری", "Go see Prof. Ali Akbari");
        Add("برو پیش استاد صفایی", "Go see Prof. Safaei");
        Add("برو پیش استاد معصومی", "Go see Prof. Masoumi");
        Add("برو پیش استاد اسقایی", "Go see Prof. Asghaei");
        Add("برو به کتابخانه", "Go to the Library");
        Add("همه مدارک جمع آوری شد!", "All documents successfully collected!");

        // ==========================================
        // 2. Common Prompts, Options & UI
        // ==========================================
        Add("بازی ذخیره شد", "Game Saved");
        Add("بارگذاری", "Load");
        Add("منوی اصلی", "Main Menu");
        Add("بازگشت به منوی اصلی", "Return to Main Menu");
        Add("بازی جدید ذخیره قبلی را پاک می‌کند. ادامه می‌دهید؟", "Starting a new game deletes your old save. Continue?");
        Add("پیشرفت ذخیره‌نشده از دست می‌رود. آخرین ذخیره بارگذاری شود؟", "Unsaved progress will be lost. Load the last save?");
        Add("پیشرفت ذخیره‌نشده از دست می‌رود. به منوی اصلی برگردیم؟", "Unsaved progress will be lost. Return to the main menu?");
        Add("حذف ذخیره ناموفق بود. دوباره تلاش کنیم؟", "Could not delete the save. Try again?");
        Add("حذف ذخیره ناموفق بود", "Could Not Delete Save");
        Add("ذخیره بازی ناموفق بود", "Could Not Save Game");
        Add("ذخیره معتبری پیدا نشد", "No Valid Save Found");
        Add("بارگذاری بازی ناموفق بود", "Could Not Load Game");
        Add("بله", "Yes");
        Add("خیر", "No");
        Add("مکالمه", "Talk");
        Add("ممنون", "Thank you");
        Add("تایید و شروع بازی", "Confirm & Start");
        Add("شروع بازی", "Start Game");
        Add("خروج", "Exit");
        Add("طراحان", "Credits");
        Add("ادامه بازی", "Resume");
        Add("برگشت", "Back");
        Add("تنظیمات", "Settings");
        Add("صدا", "Audio");
        Add("موسیقی", "Music");
        Add("افکت صوتی", "SFX");
        Add("زبان", "Language");
        Add("در چالش شکست خوردی", "Challenge Failed!");
        Add("خب مثل اینکه باید دوباره تلاش کنم", "Looks like I need to try again...");
        Add("خب بیا اینم مدرک", "Alright, here is your signed certificate.");
        Add("خب بیا اینم مدرکت", "Alright, here is your signed certificate.");
        Add("شما در همین طبقه هستید!", "You are already on this floor!");
        Add("آیا حاضر هستی که در چالش من شرکت کنی؟", "Are you ready to take on my academic challenge?");
        Add("آیا حاضر هستی که وارد کلاس بشی؟", "Are you ready to enter the classroom?");
        Add("تعداد تلاش ها :", "Attempts:");
        Add("امتیاز شما", "Your score");
        Add("امتیاز هوش مصنوعی", "AI score");
        Add("مهندس بفرما معینی پور!", "Hey, Engineer! Grab a bite at Moeinipour's!");
        Add("بفرمایین معینی پور!", "Come grab a bite at Moeinipour's!");
        Add("خطر برق گرفتگی", "Danger: High Voltage Hazard!");
        Add("به به وقت غیبت عصرانه س!", "Ah, prime time for afternoon hallway gossip!");
        Add("واقعا خوابیدن تو نماز خونه بین کلاسا عالیه", "Seriously, taking a nap in the prayer room between lectures is heavenly.");

        // ==========================================
        // 3. Amozesh Phase 0 (Arrival & Orientation)
        // ==========================================
        Add("سلام اومدم برای تحویل مدرک", "Hello, I'm here to submit my registration documents.");
        Add("وقت ناهار نمازه برید بعدا بیاید", "It's lunch and prayer break right now. Please come back later.");
        Add("الان که 8 صبحه :| این مدارک من خدمت شما یه نگاه بندازید...", "It's literally 8 in the morning :| Here are my documents, please just take a look...");
        Add("الان که ۸ صبحه :| این مدارک من خدمت شما یه نگاه بندازید", "It's literally 8 in the morning :| Here are my documents, please just take a look...");
        Add("خاک بر سرت این همش مشکل داره تو چطوری بهشتی قبول شدی؟", "Good grief, these are riddled with errors! How on earth did you get accepted into Beheshti?!");
        Add("چه طرز حرف زدنه. حالا باید چیکار کنم؟", "Excuse me, what kind of attitude is that? What am I supposed to do now?");
        Add("ببین… بستگی به خودت داره میتونه 5 دقیقه طول بکشه یا 5 ساعت.", "Look... it entirely depends on you. It could take 5 minutes, or 5 hours.");
        Add("ببین… بستگی به خودت داره میتونه ۵ دقیقه طول بکشه یا ۵ ساعت.", "Look... it entirely depends on you. It could take 5 minutes, or 5 hours.");
        Add("یعنی چی؟", "What do you mean by that?");
        Add("هر کدوم از مدارک دست یکی از اساتیده،برو پیش هر کدوم از اساتید، مدارکت رو بگیر و بیارشون پیش من", "Each missing document is held by a professor. Go track them down, get their signatures, and bring them back to me.");
        Add("هر کدوم از مدارک دست یکی از اساتیده، برو پیش هر کدوم از اساتید، مدارکت رو بگیر و بیارشون پیش من", "Each missing document is held by a professor. Go track them down, get their signatures, and bring them back to me.");
        Add("وکی حالا باید چیکار کنم؟", "Alright, so where do I start?");
        Add("اوکی حالا باید چیکار کنم؟", "Alright, so where do I start?");
        Add("خب الان باید بری پیش استاد مظاهری، ایشون در کلاس 009 دارن کاربینی تدریس می کنن", "First, go see Professor Mazaheri. He's currently teaching Field Observation in Room 009.");
        Add("خب الان باید بری پیش استاد مظاهری، ایشون در کلاس ۰۰۹ دارن کاربینی تدریس می کنن", "First, go see Professor Mazaheri. He's currently teaching Field Observation in Room 009.");

        // ==========================================
        // 4. Amozesh Phase 1 (Mazaheri to Malek)
        // ==========================================
        Add("خب اینم از مدرک حالا میشه ثبت نامم کنی؟", "Alright, here's the document. Can you complete my registration now?");
        Add("هه فشار بخور، این اولیش بود هنوز کلییی کسری مدرک داری، از 8 مدرکی که باید تحویل بدی 6 تاش ناقصه.", "Don't hold your breath! That was just the first one—you're still missing a whole stack. Out of 8 required papers, 6 are still missing.");
        Add("هه فشار بخور، این اولیش بود هنوز کلییی کسری مدرک داری، از ۸ مدرکی که باید تحویل بدی ۶ تاش ناقصه.", "Don't hold your breath! That was just the first one—you're still missing a whole stack. Out of 8 required papers, 6 are still missing.");
        Add("فشار بخور،این اولیش بود هنوز کلی کسری مدرک داری", "Don't hold your breath! That was just the first one, you still have a whole pile missing.");
        Add("چیییی؟ یاعلیییی.", "Whaaat?! Oh man, you've got to be kidding me...");
        Add("همینس که هست.", "It is what it is, deal with it.");
        Add("عه چرا یه دفععه لهجه اصفهانی گرفتین؟ اصالتا اصفهانی هستین؟", "Wait, why did you suddenly switch to an Isfahani accent? Are you originally from Isfahan?");
        Add("عه چرا یه دفعه لهجه اصفهانی گرفتین؟ اصالتا اصفهانی هستین؟", "Wait, why did you suddenly switch to an Isfahani accent? Are you originally from Isfahan?");
        Add("ه تقصیر این دیالوگ نویسمه خودش اصفهانیه وگرنه خودم تورکم.", "Nah, blame our scriptwriter—he's Isfahani. Personally, I'm Azeri Turk.");
        Add("نه تقصیر این دیالوگ نویسمه خودش اصفهانیه وگرنه خودم تورکم.", "Nah, blame our scriptwriter—he's Isfahani. Personally, I'm Azeri Turk.");
        Add("واقعا نمیفهمم چی میگی", "I honestly have no clue what you're talking about...");
        Add("هیچی ولش کن", "Never mind, forget I said anything.");
        Add("خب میشه بگی استاد بعدی کیه؟", "Okay, can you just tell me who the next professor is?");
        Add("استاد بعدی دکتر ملک، دارن در کلاس 111 کاربینی تدریس می کنند.", "The next professor is Dr. Malek. He is currently lecturing in Room 111.");
        Add("استاد بعدی دکتر ملک، دارن در کلاس ۱۱۱ کاربینی تدریس می کنند.", "The next professor is Dr. Malek. He is currently lecturing in Room 111.");

        // ==========================================
        // 5. Amozesh Phase 2 (Malek to Shekofteh)
        // ==========================================
        Add("وای… چقدر… طول کشید اینم از مدرک سوم.", "Phew... that took forever! Here's the third document.");
        Add("خب اینم از مدرک دوم، به زور بیدارم واقعا..", "Well, here's the second document. I can barely keep my eyes open, honestly...");
        Add("الان دیگه واقعا وقت نماز و ناهاره. برو یه نیم ساعت دیگه بیا", "Now it's genuinely prayer and lunch time. Go take a walk and come back in half an hour.");
        Add("چی؟ خب اینطوری که من تا آخر شب هم نمی‌تونم ثبت نام رو تموم کنم.", "What?! If this keeps up, I won't finish registration by midnight!");
        Add("چی؟ خب اینطوری که من تا آخر شب هم نمی تونم ثبت نام رو تموم کنم.", "What?! If this keeps up, I won't finish registration by midnight!");
        Add("خب… به من چه؟", "Well... how is that my problem?");
        Add("خب یعنی اینکه آدم بیشو..", "Well, it means people should have some decency and not be so insensiti--");
        Add("چی؟ چی گفتی عزیزم؟", "Excuse me? What was that, sweetie?");
        Add("هیچی گفتم اگه میشه… امکانش هست… لطفا… کار های منو پیش ببرید.", "Nothing! I just said if it's possible... if you could kindly... please process my papers.");
        Add("حالا که خواهش می کنی یه کاری می کنم برات، بعدی دکتر علی اکبریه", "Since you asked so nicely, I'll do you a favor. Next up is Dr. Ali Akbari.");
        Add("حالا که خواهش می‌کنی یه کاری می‌کنم برات، بعدی دکتر علی اکبریه", "Since you asked so nicely, I'll do you a favor. Next up is Dr. Ali Akbari.");
        Add("اسم و فامیلشون علی اکبریه؟", "Is his full name Ali Akbari?");
        Add("نه، صادق علی اکبری کلاسشون هم در 101 داره برگزار میشه.", "No, Sadegh Ali Akbari. His class is currently being held in Room 101.");
        Add("نه، صادق علی اکبری کلاسشون هم در ۱۰۱ داره برگزار میشه.", "No, Sadegh Ali Akbari. His class is currently being held in Room 101.");

        // ==========================================
        // 6. Amozesh Phase 3 (Ali Akbari to Safaei)
        // ==========================================
        Add("خب اینم از استاد علی اکبری و مدرک چهارم.", "Alright, got through Dr. Ali Akbari and here is document number four.");
        Add("خب خب چطور بود؟", "Well well, how did that go?");
        Add("هنوز نیومده ازم کوئیز گرفتن:(", "I barely set foot in the room and he gave me a pop quiz! :(");
        Add("درستش هم همینه، حالا کجاشو دیدی، ددلاین ها در انتظارته.", "That's standard procedure! You haven't seen anything yet—just wait until assignment deadlines hit.");
        Add("هعی.. خب حالا استاد بعدی کیه؟", "Sigh... Alright, who's the next professor?");
        Add("استاد بعدی… دکتر صفایی که در کلاس 009 هستند.", "The next professor is Dr. Safaei. He is currently in Room 009.");
        Add("استاد بعدی… دکتر صفایی که در کلاس ۰۰۹ هستند.", "The next professor is Dr. Safaei. He is currently in Room 009.");

        // ==========================================
        // 7. Amozesh Phase 4 (Safaei to Masoumi)
        // ==========================================
        Add("اینم از paper پنجم که دکتر صفایی امضا کردن", "Here's paper number five, signed by Dr. Safaei.");
        Add("خسته نباشی، فقط 2 تا مدرک دیگه مونده!", "Good job! Only 2 more documents left to go!");
        Add("خسته نباشی، فقط ۲ تا مدرک دیگه مونده!", "Good job! Only 2 more documents left to go!");
        Add("مرسی که حداقل روحیه میدی، استاد بعدی کیه؟", "Thanks for the encouragement at least. Who is the next professor?");
        Add("استاد معصومی دارن در کلاس 108 تدریس می کنن زود برو تا کلاسش تموم نشده.", "Professor Masoumi is teaching in Room 108. Hurry up before his lecture ends.");
        Add("استاد معصومی دارن در کلاس ۱۰۸ تدریس می کنن زود برو تا کلاسش تموم نشده.", "Professor Masoumi is teaching in Room 108. Hurry up before his lecture ends.");

        // ==========================================
        // 8. Amozesh Phase 5 (Masoumi to Asghaei)
        // ==========================================
        Add("اینم از هفتمین مدرک. خداروشکررر که تموم شد.", "Here's the seventh document. Thank goodness, we're finally done!");
        Add("می بینم که وضع ریاضیت هم مثل آیندت داغونه.", "I see your math skills are just as bleak as your academic future.");
        Add("چرا؟", "Why?!");
        Add("نابغه این 6امین مدرک بود، هنوز یه مدرک دیگه مونده", "Genius, that was only the 6th document. You still have one more left.");
        Add("نابغه این ۶امین مدرک بود، هنوز یه مدرک دیگه مونده", "Genius, that was only the 6th document. You still have one more left.");
        Add("ای بابااااا", "Oh come onnnnn!");
        Add("هی هی هی ها ها ها", "Hehehe hahaha!");
        Add("فقط بگو استاد بعدی کیه؟", "Just tell me who the next professor is, please.");
        Add("بعدی استاد اسقایی، در کلاس 112 مشغول تدریس هستن.", "Next is Professor Asghaei. He is lecturing in Room 112.");
        Add("عدی استاد اسقایی، در کلاس۱۱۲ مشغول تدریس هستن.", "Next is Professor Asghaei. He is lecturing in Room 112.");
        Add("حله پس من رفتم.", "Got it, on my way.");
        Add("فقط یه چیزی، ایشون یکمی حساسن که سر کلاس مزاحمشون بشی، باید دزدکی بری مدرکتو برداری.", "Just one thing: he is extremely strict about classroom interruptions. You'll have to sneak in quietly to retrieve your paper.");
        Add("مگه قرار نبود فقط قبولی تو دانشگاه سخت باشه؟ پس این ثبت نامش چی میگه:(((", "Wasn't getting into college supposed to be the hard part?! Why is this registration such an ordeal?! :(((");
        Add("حالا بذار بعدشو ببینی:)))", "Haha, just wait until the actual semester starts! :)))");

        // ==========================================
        // 9. Amozesh Phase 6 (Asghaei to Twist 404)
        // ==========================================
        Add("خب دیگه…تموم شد دیگه آره؟", "Alright then... we're finally done, right?");
        Add("بذار یه نگاه بندازم…. اوه. بدبخت شدی…", "Let me take a look... Uh oh. You're in deep trouble...");
        Add("یعنی چی؟ چی شده؟", "What do you mean?! What happened?!");
        Add("دستم خورد همه مدارکتو اشتباهی پاک کردم حالا باید همشو از اول بگیری", "My hand slipped and I accidentally deleted all your records. You'll have to get them all signed from scratch.");
        Add("چیییی؟:/", "WHAAAT?!?! :/");
        Add("نمی دونم والا هرچی سرچ می کنم می زنه 404NotFound.", "I don't know, whatever I search in the portal comes back with '404 Not Found'!");
        Add("خب یه کاری کننننننن", "Well DO SOMETHING about it, pleaseeee!");
        Add("همینه که هست. وقت ناهار و نماز اومدی دو قورت و نیمت هم باقیه؟", "It is what it is. You interrupt my lunch break and now you're giving me an attitude?");
        Add("یعنی راه دیگه ای نیست؟ دوباره برم پیش همه اساتید؟", "Is there really no other way?! I have to go through every single professor again?!");
        Add("چرا یه راه دیگه هست… ببین داخل کتابخونه بایگانی مدارک هست، برو طبقه سوم کپی مدارکتو بگیر، بیار.", "Well, there is an alternative... Head over to the library archives on the 3rd floor; grab backup copies of your records and bring them back.");

        // ==========================================
        // 10. Amozesh Phase 7 (Finale)
        // ==========================================
        Add("خب اینم از کپی مدارکم، دیگه چی؟ باز باید چیکار کنم؟ حالا هم حتما سامانه قطعه آره؟", "Here are the archive copies of all my papers. What now? Let me guess, the system is offline again?");
        Add("سامانه که یه 3 سالی هست قطعه گل مدارکتو بده ببینم", "Sweetheart, the university portal has been offline for 3 years! Hand over your papers, let me see.");
        Add("سامانه که یه ۳ سالی هست قطعه گل مدارکتو بده ببینم", "Sweetheart, the university portal has been offline for 3 years! Hand over your papers, let me see.");
        Add("بفرمایید", "Here you go.");
        Add("خب… اینم از این عزیزم همه چیز درست به نظر میرسه فقط یه چیزی…", "Alright... everything looks in order here, dear. Just one little thing...");

        // ==========================================
        // 11. Library & Archive (TA Grading Dialogues)
        // ==========================================
        Add("سلام من از طرف آموزش اومدم گفتن بیام از بایگانی مدارکمو بگیرم", "Hello, Education sent me. They told me I could retrieve backup copies of my registration documents from the archives.");
        Add("ای بابا یکی دیگه؟ تو نفر 65امی هستی که امروز اومدی. چرا اینقدر شما حواس پرتین؟", "Oh great, another one? You're the 65th student to show up today! Why are freshmen so absent-minded?");
        Add("ای بابا یکی دیگه؟ تو نفر ۶۵امی هستی که امروز اومدی. چرا اینقدر شما حواس پرتین؟", "Oh great, another one? You're the 65th student to show up today! Why are freshmen so absent-minded?");
        Add("آره، آره تو راست میگی. آموزش مدرکتو گم کرده مگه نه؟", "Yeah, yeah, sure you did. Education 'lost' your documents again, right?");
        Add("ولی آموش مدرک منو..", "But Education really did--");
        Add("ولی آموزش مدرک منو..", "But Education really did--");
        Add("ببین من سرم خیلی شلوغه، تو بیا جای من برگه بچه ها‌ رو تصحیح کن تا مدارکتو پیدا کنم", "Look, I'm completely swamped. Take over grading these student exam papers for me while I dig through the files for your documents.");
        Add("باوشه ولی چطوری تصحیح کنم؟ من که اصلا چیزی بلد نیستم", "Okay, but how do I grade them? I don't know the first thing about grading CS exams!");
        Add("هرطور دلت خواست اصلا خواستی تاس بریز نمره بده", "Grade however you like—roll a die if you have to, just get through them!");
        Add("عجب! مش رجب! یعنی اینطوری داخل دانشگاه نمره می دن؟", "Good grief! Is this seriously how university exams are graded?!");
        Add("سوال نپرس تصحیح کن! فقط بعد از تصحیح برگه ها رو درست دسته بندی کن", "Quit asking philosophical questions and start grading! Just make sure you categorize the papers correctly into High, Medium, and Low.");
        Add("بابا به خدا..", "Oh, come on...");
        Add("خب آماده ای برگه ها رو تصحیح کنی؟", "So, are you ready to grade these exam papers?");
        Add("از این تصمیم مطمئنی؟", "Are you sure about this decision?");
        Add("خب اینم از مدرک هات راستی یه 2 تا نامه دیدم دستت اونا چی بودن؟", "Alright, here are your signed certificates. By the way, I saw two letters in your hand—what were those?");
        Add("خب اینم از مدرک هات راستی یه ۲ تا نامه دیدم دستت اونا چی بودن؟", "Alright, here are your signed certificates. By the way, I saw two letters in your hand—what were those?");
        Add("چیز خاصی نبودن… خودتون بعدا میفهمین.... فعلا!!!", "Nothing important... you'll find out in due time. Catch you later!");
        Add("سلام متاسفانه شما در تصحیح درست عمل نکردید و بیش از حد بچه ها رو پاس کردید، متاسفانه مجبوریم عذر شما رو بخوایم!", "Official Notice: Regrettably, your evaluation was far too lenient—you passed way too many students! The department has no choice but to terminate your position.");
        Add("سلام متاسفانه شما در تصحیح درست عمل نکردید و خیلی از بچه ها رو انداختید، شکایات هایی از شما شده و متاسفانه مجبوریم عذر شما رو بخوایم!", "Official Notice: Unfortunately, your grading standards were excessively harsh; an alarming number of students failed. Formal grievances have been filed, so we must relieve you of your duties.");
        Add("سلام متاسفانه شما در تصحیح خوب عمل کردید ولی خب از اونجایی که خوب عمل کردید مجبوریم اخراجتون کنیم.", "Official Notice: You actually performed exceptionally well in your grading duties... but ironically, because your standards were too accurate, the committee has decided to dismiss you anyway.");
        Add("اسم: سیمین فرنوش شماره دانشجویی: 97404238 نمره تصحیح 19.75 سلام استاد خسته نباشین خیلی ممنون از تدریس خوبی که داشتید. شما یکی از بهترین اساتیدی بودید که در این ترم و حتی در دوره کارشناسی باهاشون کلاس داشتم، امیدوارم هرجا که هستید سالم و سلامت باشید", "Name: Simin Farnoosh | Student ID: 97404238 | Grade: 19.75\n'Dear Professor, thank you so much for your inspiring lectures this semester. You have been one of the most remarkable instructors throughout my undergraduate studies. Wishing you health and scholarly success!'");
        Add("اسم: سیمین فرنوش شماره دانشجویی: ۹۷۴۰۴۲۳۸ نمره تصحیح ۱۹.۷۵ سلام استاد خسته نباشین خیلی ممنون از تدریس خوبی که داشتید. شما یکی از بهترین اساتیدی بودید که در این ترم و حتی در دوره کارشناسی باهاشون کلاس داشتم، امیدوارم هرجا که هستید سالم و سلامت باشید", "Name: Simin Farnoosh | Student ID: 97404238 | Grade: 19.75\n'Dear Professor, thank you so much for your inspiring lectures this semester. You have been one of the most remarkable instructors throughout my undergraduate studies. Wishing you health and scholarly success!'");

        // ==========================================
        // 12. Professor Safaei (Logic Lecture & Options)
        // ==========================================
        Add("خب خوش اومدید بچه ها ما اومدیم داخل این کلاس درمورد discrete mathmatics صحبت کنیم! درسته که جلسه اوله ولی از همین الان عقبیم، پس بدون هیچ waste of timeیی بریم سر درس: subject این جلسه علم logic هست: علم منطق مجموعه ای از قواعد منطقی هست که ما اجازه میدن درمورد منطق، منطقی صحبت کنیم.",
            "Welcome everyone! We're here to dive into Discrete Mathematics. I know it's only session one, but we are already running behind schedule! So without any waste of time, let's jump straight to our subject: Logic! The science of logic is a formal framework that allows us to reason about reasoning itself.");

        Add("ببینید علم منطق علم ساده ای نیست، مثلا یه مثال برای شما بزنم: شما تا حالا به این جمله فکر کردید آدم حیوان است، دانشجو آدم است: پس دانشجو حیوان است؟ خب این جمله خیلی نکات پنهانی داخلش هست البته من خودم خیلی در این زمینه ادعایی ندارم، سر رشته واقعی در این زمینه رو دکتر معصومی دارند ولی اگر خواستید بیاید با هم دیگه در این زمینه پیپر می دیم.",
            "Now, formal logic is deceptively subtle. Let me give you a classic example: Have you ever considered the syllogism: 'Humans are biological organisms; students are humans; therefore students are biological organisms'? There are deep epistemological subtleties here. I don't claim to be the foremost authority—Dr. Masoumi is the real expert in this domain—but if anyone is interested, we can co-author a paper on it.");

        Add("paper دادن از اوجب واجبات است اگر دوست داشتید می تونیم با هم دیگه یه tea talk داشته باشیم و درمورد subject مورد interest تون صحبت کنیم همین چند وقت پیش بود یه نفر اومد پیشم tea talk کنیم وسط صحبتمون بود که متوجه شدم دچار افسردگی degree 3 شده و می خواد sucide کنه، صحبت کردیم و قانعش کردم به جای خودکشی بره تیمارستان. خب that's a win isn't it?",
            "Publishing papers is the absolute highest calling of academia! If you're interested, we can schedule an afternoon tea talk and brainstorm your research interests. Just recently, a student came to my office for a tea talk; midway through, I realized they were suffering from stage-3 severe depression and contemplating drastic measures. We had an extensive dialogue, and I persuaded them to seek clinical counseling instead. Well, that's a decisive win, isn't it?");

        Add("bale dashtam migoftam kholase be careful bashid ke ye vaght ab beheshti( i mean behestri water for thisnoobs who don't undertand fingilish) ro nakohrid ke corroput mishid. In harf man ro hesabi be gosh besparid. Movazeb bashid!",
            "Indeed, as I was saying: be extremely cautious never to drink the raw tap water up here on the Beheshti mountain, or you'll get corrupted! Take my word as essential academic advice. Stay vigilant!");

        // Safaei Option responses
        Add("استاد میشه یکمی درمورد تجربیاتتون در منطق صحبت کنین؟", "Professor, could you share more about your personal research in mathematical logic?");
        Add("استاد خسته نباشین، برای همین جلسه بسه", "Thank you professor, that will be enough for today's session.");
        Add("استاد میشه یه دور دیگه این موضوع رو توضیح بدید؟", "Professor, could you elucidate that theoretical point once more?");
        Add("استاد خسته نباشین", "Thank you for the lecture, Professor.");
        Add("استاد میشه درمورد پیپر دادن یه ذره صحبت کنین؟", "Professor, could we elaborate on publishing academic papers?");
        Add("استاد طبق این حرفتون اگر گاوداری مکان باشد و دانشگاه گاوداری باشد در این صورت دانشگاه مکان است؟", "Professor, by that syllogism, if a cattle ranch is a location, and this university operates like a cattle ranch, does that formally prove the university is a physical location?");
        Add("استاد این چقدر مربوط به درسه واقعا!", "Professor, how deeply relevant to the syllabus is this really?!");
        Add("mn dgh nmt.", "I can't take this anymore...");
        Add("یره چی‌ کو؟", "What on earth are you talking about?!");
        Add("کاملا موافقم", "I wholeheartedly concur.");
        Add("استاد بس کنم خستم.", "Professor, please, I'm completely exhausted.");
        Add("باع", "Baah!");

        // ==========================================
        // 13. Professor Masoumi (Syllogisms & Logic Puzzles)
        // ==========================================
        Add("خب بیا بیا اینجا ببینم پسر خوب این مدرک مدرک که میگی چی هست؟ اصلا کی گفته مدرکی وجود داره؟", "Well now, come over here, young scholar. This 'certificate' you keep asking about—what constitutes its objective reality? Who even proved a certificate exists in the first place?");
        Add("من داخل سامانه ثبت نام کردم", "I submitted my formal registration into the portal.");
        Add("سامانه مدرک من رو ثبت کرده", "The portal logged and authenticated my certificate.");
        Add("پس مدرکی وجود داره", "Therefore, an authentic certificate objectively exists.");
        Add("خب باشه اصلا راست میگی، یه مدرکی وجود داره ولی کی گفته اینجا دانشگاهه؟ شاید اشتباه اومدی اصلا اینجا دانشگاه نیست", "Fair enough, suppose a document exists. But what axiomatic proof do you have that this building is an actual university? Perhaps you wandered into an illusion and this is no academic institution at all.");
        Add("دانشگاه جاییه درس کارشناسی، ارشد، دکتری تدریس میشه", "A university is defined as an institution where undergraduate and postgraduate curricula are taught.");
        Add("اگه اینجا درس تدریس میشه", "If accredited academic curricula are indeed being taught here...");
        Add("پس دانشگاهه", "Then by definition, this institution is a university.");
        Add("وایسا ببینم اصلا یه سوال گنده تر کی گفته من استاد این دانشگاهم؟ شاید من یه پرنده باشم. در بازه، باز هم پرندس. پس پرندس. پس… من گرگم.", "Hold on! An even more profound epistemological conundrum: Who proved I am a faculty professor here? Perhaps I am a majestic falcon. The door is open; a falcon is airborne. Thus, airborne implies falcon... therefore, I am a wolf!");
        Add("تو اینجا تدریس می کنی", "You actively deliver lectures and evaluate students here.");
        Add("اگر کسی اینجا تدریس می کنه پس استاده", "If an individual delivers academic lectures here, they possess professorial status.");
        Add("در نتیجه تو استاد هستی", "Consequently, you are proven beyond doubt to be our professor!");

        // ==========================================
        // 14. Other Professors (Mazaheri, Malek, Ali Akbari, Asghaei)
        // ==========================================
        // Professor prompts, lecture dialogue, and grading papers.
        Add("آیا حاضر هستی که چالش رو شروع کنی؟",
            "Are you ready to start the challenge?");
        Add("خب بیا اینم مدرک ات",
            "Alright, here's your certificate.");
        Add("اسم: مبینا نمکی شماره دانشجویی:401223039 نمره تصحیح: 0 صلام من فامیل آقای فلانی حثطم که دیروز استاد بهمانی نماینده بیسار جا سفارش منو کردن اگر امکانش هست نمره منو 19.75 بدید که کسی شک نکنه",
            "Name: Mobina Namaki\nStudent ID: 401223039\nGrade: 0\n\n" +
            "Hi, I'm related to Mr. So-and-so. Yesterday, Professor Such-and-such put in a word for me. Could you give me 19.75 so nobody gets suspicious?");
        Add("سلام متاسفانه شما در تصحیح درست عمل نکردید و بیش از حد بچه ها رو پاس کردید، شکاهیت هایی از شما شده و متاسفانه مجبوریم عذر شما رو بخوایم!",
            "Unfortunately, you didn't grade the papers correctly and passed too many students. We've received complaints and have to let you go.");
        Add("اسم: محمد رضا جاویدی شماره دانشجویی: 401293082 نمره تصحیح: 0 پایین برگه: با رفیقم قرار گذاشتیم تقلب کنیم ولی وقتی رفتیم سر جلسه هیچی تقلب نداد: نیش عقرب خوش تر از است از زهر دوست که دوست بر دل می زند عقرب به پوست از برای نیش عقرب چاره است ای امان و صد امان از زهر دوست دیگه استاد خودت میدونی و خدای خودت.",
            "Name: Mohammad Reza Javidi\nStudent ID: 401293082\nGrade: 0\n\n" +
            "At the bottom of the page: My friend and I agreed to cheat, but when the exam started, he wouldn't share a single answer. A scorpion's sting is kinder than a friend's poison: the scorpion stings the skin, but a friend stings the heart. There's a remedy for a scorpion's sting. But a friend's poison? Heaven help me. Anyway, Professor, that's between you and God now.");
        Add("اسم:سارا فرنوش شماره دانشجویی:97404238 نمره تصحیح 19.75 سلام استاد خسته نباشین خیلی ممنون از تدریس خوبی که داشتید. شما یکی از بهترین اساتیدی بودید که در این ترم و حتی در دوره کارشناسی باهاشون کلاس داشتم، امیدوارم هرجا که هستید سالم و سلامت باشید",
            "Name: Sara Farnoosh\nStudent ID: 97404238\nGrade: 19.75\n\n" +
            "Hello, Professor. Thank you for teaching us so well. You've been one of my best professors this term and in my entire undergraduate degree. I hope you're healthy and happy wherever you are.");
        Add("اسم: احمد محسن محمود شماره دانشجویی:403293081 نمره تصحیح: 7.75 جواب در پایین برگه پایین برگه: من اگه جواب رو بلد بودم همونجا می نوشتم، گفتم بیایم پایین یه گوشه که خلوت باشه، میشه منو پاس کنی؟",
            "Name: Ahmad Mohsen Mahmoud\nStudent ID: 403293081\nGrade: 7.75\nAnswer at the bottom of the page.\n\n" +
            "If I knew the answer, I'd have written it up there. I just wanted a quiet corner down here to ask: could you pass me?");
        Add("اسم: محمد معین منتظر ظهور کندلجی شماره دانشجویی: 403253099 نمره تصحیح: خالی سلام آدرس خونتون: پاسداران دختر 6 سالت داخل مهدکودک نمونه تحصیل می کنه چقدر هم که نازه همسرت هم داخل انستیتو بازی سازی کار می کنه اگر زن و بچت رو دوست داری پاسم کن.",
            "Name: Mohammad Moein Montazer Zohour Kandalaji\nStudent ID: 403253099\nGrade: blank\n\n" +
            "Hello. You live in Pasdaran. Your six-year-old daughter goes to Nemooneh Kindergarten. She's adorable. Your spouse works at the Game Development Institute. If you love your family, pass me.");
        Add("اسم: مهناز معینی پور شماره دانشجویی: 40023058 نمره تصحیح: 9.75 سلام استاد من هیچی بلد نیستم ولی شخصیت و وقار خوبی دارم اگر میشه تورو خدا پاسم کنین اگر خواستین این شمارمه: 0990909076 تماس بگیرید درمورد نمرم صحبت کنیم.",
            "Name: Mahnaz Moeinipour\nStudent ID: 40023058\nGrade: 9.75\n\n" +
            "Hello, Professor. I don't know any of the answers, but I have a good character and a dignified bearing. Please, for God's sake, pass me. If you'd like to talk about my grade, you can call me at 0990909076.");
        Add("اسم: خالی باشه شماره دانشجویی:403293082 نمره تصحیح: 2 سلام دخترم.",
            "Name: blank\nStudent ID: 403293082\nGrade: 2\n\n" +
            "hi im girl");
        Add("اسم: ماهان خزایی شماره دانشجویی: 403253099 نمره تصحیح: 9.5 سلام استاد خسته نباشید، هفته پیش عمم مرد، به خاطر همین مجبور شدیم برای مراسم ختم بریم خونه پدربزرگم در روستا. در راه با یه تریلی 18 چرخ تصادف کردیم و کل خاندانمون یه جا مردن. من که زنده مونده بودم مجبور شدم کل راه رو پیاده تا خونه برگردم و به خاطر همین نتونستم درس بخونم اگر امکانش هست من رو پاس کنین",
            "Name: Mahan Khazaei\nStudent ID: 403253099\nGrade: 9.5\n\n" +
            "Hello, Professor. My aunt died last week, so we had to go to my grandfather's house in the village for the funeral. On the way, we crashed into an eighteen-wheeler, and the whole family died. I survived and had to walk all the way home, so I couldn't study. Could you please pass me?");
        Add("نامه از مدیریت: سلام استاد عزیز دقت کنین که به تازگی شکایت های زیادی از شما توسط دانشجویان مطرح شده در تصحیح ها دقت کنید وگرنه مجبوریم که پروندتان را به کمیته انضباطی تحویل و بعد اخراج بدهیم.",
            "Letter from the administration\n\n" +
            "Dear Professor, we've recently received several student complaints about your grading. Please take greater care. Otherwise, we'll have to refer your case to the disciplinary committee and dismiss you.");
        Add("اسم: خالی باشه شماره دانشجویی:خالی باشه نمره تصحیح: 17.75 سلام، پسرم.",
            "Name: blank\nStudent ID: blank\nGrade: 17.75\n\n" +
            "hi im boy");
        Add("اسم: حمید مهدوی شماره دانشجویی: 400213043 نمره تصحیح: 0.5 اوستاد سن بیل امواتین قویما من دوشوم بو 7 ایمجی دفعه دی بو درسی گوتورم اوزون بولورسن کی من نجه بو درسی سؤوؤرم و هر ترم سن‌نن گوتورم (دانشگاه دا آیری استاد یوخدی بو درسه) سن بیل 7 جدین پاس اله منی مایماخ گده",
            "Name: Hamid Mahdavi\nStudent ID: 400213043\nGrade: 0.5\n\n" +
            "Professor, for the sake of your departed loved ones, don't let me fail. This is my seventh time taking this course. You know how much I love it and that I take it with you every term. (Nobody else at the university teaches it.) For your seven ancestors' sake, pass me, you fool.");
        Add("از این تصمیم مطمعنی؟",
            "Are you sure about this decision?");
        Add("آیا ready هستی که کِلَس رو start کنیم؟",
            "Are you ready to get this class started?");
        Add("ببینید علم منطق علم ساده ای نیست، مثلا یه مثال برای شما بزنم: شما تا حالا به این جمله فکر کردید آدم حیوان است، دانشجو آدم است: پس دانشجو حیوان است؟ خب این جمله خیلی نکات پنهانی داخلش هست البته من خودم خیلی در این زمینه ادعایی ندارم، سر رشته واقعی در این زمینه رو دکتر مع صومی دارند ولی اگر خواستید بیاید با هم دیگه در این زمینه پیپر می دیم.",
            "Logic isn't easy. Let me give you an example. Have you ever thought about this? A human is an animal. A student is a human. So a student is an animal. There's a lot hiding in that argument. I don't claim to be an expert. Dr. Masoumi is the real authority, but if you like, we can write a paper on it together.");
        Add("استاد میشه درمورد پیپیر دادن یه ذره صحبت کنین؟",
            "Professor, could you talk a little about publishing papers?");
        Add("بسم الله الرحمن الرحیم، ضمن تبریک برای قبولی داخل دانشگاه بهشتی، این دانشگاه یکی از بهترین دانشگاه های سراسر کشور است که به تازگی از رتبه 500 به رتبه 447 صعود کرده، نکته ای که باید بهتون بگم: اینه که شما باید به چارت توجه کنید، خروج از چارت، خط قرمز ماست، شما باید هر طور شده در 8 ترم دانشگاه رو تموم کنین شاید بپرسین چطوری؟ باید بگم ممنونم شما چطورین. اگر 7 ترمه تموم کنین که چه بهتر. البته بعضی از دانشجویان هم هستن که میرن کار های متفرقه انجام می دن یا سر کار میرن ما این افراد رو کارشون رو تایید نمی کنیم و بعضا این افراد اصلا میرن سر کار و 9 ترمه دانشگاه رو تموم میکنن باز هم میگم این افراد مورد تایید ما نیستند و ما تاییدشون نمی کنیم موضوع دیگه که باید بهش بپردازیم نمره هست. ببینید دانشگاه روی نمره خیلی حساسه و نمره براش اهمیت داره، سعی کنین نمرتون رو بالا نگه دارید این بعدا در دانشگاه و حتی کار کردن خیلی قراره تاثیر بذاره حالا درسته که هیچ جا به معدل دانشگاه نگاه دیگه نمی کنن و حتی برای اپلای هم مقاله داشتن مهم تر از نمره هست ولی خب تمام اینها دلیل نمیشه که شما نمرتون رو پایین نگه دارید. نکته دیگه که باید بهش بپردازیم در مورد زوج و فرد بودن هست ببینید دانشگاه برای آسانی مدیریت ورودی، شما رو به 2 دسته تقسیم کردند: یک دسته گروه زوج و یک دسته گروه فرد دقت کنین این زوجیت یا فردیت نباید باعث فاصله یا دو دستگی بین ورودی شما بشه، شما همه از یه قوم که نیستید ولی همه از یه ورودی هستید. احترام همدیگرو نگه دارید. به غیر از اون دوست دارم توجه شما رو جلب کنم به درس زیبای مدار های الکتریکی این یکی از زیباترین رشته ها در این 4 سالتون هست که حتما به درد میخوره و در سال های پیش رو به کرات ازش استفاده خواهید کرد پیشنهاد می کنم که با هر استادی که کلاس داشتید(البته استادش خودمم) حتما سر کلاس خوب گوش کنین ضمنا اگر یه منفی و مثبت رو در جواب نهایی نذاری بهت نمره نمیدم همین الان گفته باشم یه بحث دیگه که بعضی از دانشجویان ازش می نالند شیب دانشگاه و دانشکده هست درسته شیب دانشگاه زیاده ولی خب به قول معروف می گن که هرکه بامش بیش، برفش بیشتر. به هر حال بالا شهر نشینی و این حرفا دیگه. کدوم دانشگاه چنین هوای خوبی داره؟ کدوم دانشگاه چنین ویوی خوبی داره؟ درسته که بالا رفتن ازش خیلی سخته ولی خب این دوستان توجه نمی کنند که از اون طرف پاهاشون قدرتمند تر میشه. علاوه بر این. هدف دانشگاه جز تربیت دانشجوی عالم، دانشجوی عاقل و بالغ و سالم هست که از این حیث یک پیاده روی مشتی هم می کنین و عشق می کنین. خلاصه که با توجه به تمام آنچه گفته شد، ورود شما به دانشگاه، آغاز مسیر طولانی، پرفراز و نشیب، و در عین حال پر از فرصت و تجربه است. من امیدوارم که شما با پشتکار، انگیزه، و توجه به تمام جنبه‌های تحصیل و زندگی دانشگاهی، از این فرصت بهره کامل ببرید و نه تنها دانش علمی، بلکه مهارت‌های زندگی و شخصیت خود را نیز به بالاترین حد ممکن برسانید. و در نهایت، یک بار دیگر به همه شما خوش‌آمد می‌گویم، امیدوارم دوران تحصیل شما در این دانشگاه سرشار از تجربه‌های ارزشمند، رشد علمی، و موفقیت‌های متعدد باشد. از توجه شما سپاسگزارم و برایتان بهترین‌ها را آرزو می‌کنم.",
            "In the name of God, the Most Compassionate, the Most Merciful. Congratulations on getting into Beheshti University. It's one of the best universities in the country and recently rose from number 500 to number 447. One thing you must pay attention to is the course plan. Going off-plan is a red line for us. You must finish in eight semesters, one way or another. You might ask, 'How?' Well, thank you, and how are you? If you finish in seven, even better. Some students do other things or get jobs. We don't approve of that. Some even go to work and take nine semesters to finish. Again, we do not approve of them.\n\n" +
            "Now, grades. The university takes them very seriously. Keep yours up. They'll matter later, at university and when you go to work. Granted, nobody looks at your university GPA anymore, and when you're applying abroad, papers matter more than grades. Still, that's no excuse to let your grades slip.\n\n" +
            "Next, the even and odd groups. To make your cohort easier to manage, the university split you into two groups: even and odd. Don't let that divide you. You may come from different backgrounds, but you're in the same cohort. Respect one another.\n\n" +
            "I'd also like to draw your attention to the wonderful subject of electrical circuits. It's one of the finest subjects you'll study in these four years. It'll come in handy again and again. Whoever teaches your class, and of course that's me, listen carefully. And if you leave out a plus or minus sign in your final answer, you get no marks. Consider yourself warned.\n\n" +
            "Some students complain about how steep the campus is. Yes, it's steep, but as the saying goes, the bigger your roof, the more snow you get. That's life in the nicer part of town. What other university has air this good? A view this good? It's hard to walk uphill, but think of how strong your legs will become. The university aims to turn out knowledgeable, sensible, mature, healthy students. So get a good walk in and enjoy it.\n\n" +
            "All in all, entering university is the beginning of a long journey with plenty of ups and downs, opportunities, and new experiences. I hope you'll work hard, stay motivated, and take full advantage of every part of university life. Build your scientific knowledge, your life skills, and your character. Once again, welcome to Beheshti University. I wish you valuable experiences, academic growth, and every success. Thank you for listening.");

        Add("اینجا باید باگ های لینوکس رو حذف کنیم تا سیستم عامل درست کار کنه!", "We need to debug these kernel bugs in Linux so the operating system compiles correctly!");
        Add("کلاسای استاد ملک خیلی خواب آوره ولی حواست باشه خوابت نبره! وگرنه مدرکت پر!", "Dr. Malek's lecture is overwhelmingly sleep-inducing, but stay alert! If you doze off, kiss your certificate goodbye!");
        Add("کلاسای استاد علی اکبری باید هی تمرین رو ارسال کنی تا نمره کامل بگیری", "In Dr. Ali Akbari's class, you must continuously resubmit your assignments until you achieve a perfect score.");
        Add("سر کلاس استاد صفایی نباید سوال نامربوط بپرسی وگرنه مدرکت رو نمیده", "Never ask off-topic questions in Dr. Safaei's class, or he will refuse to sign your papers.");
        Add("کلاس استاد معصومی باید همه چیز رو اثبات کنی وگرنه مدرکتو بهت نمیده!", "In Dr. Masoumi's class, every single assertion must be mathematically proven, or no certificate for you!");
        Add("وقتی که استاد اسقایی حواسش نیست سریع برو مدرکتو بگیر و فرار کن!", "Wait until Professor Asghaei turns his back—then swiftly grab your certificate and make a dash for the exit!");
        Add("اگه دنبال مدرکت اومدی با مسئول کتابخونه صحبت کن", "If you're seeking your paperwork, go consult the archive librarian.");

        // ==========================================
        // 15. All Campus, Floor & Hallway Student NPCs (56 Lines)
        // ==========================================
        Add("باورم نمیشه رزرو غذای هفته دیگه قراره بهمون کباب کوبیده بدن! چه غذاهای شیکی", "I can't believe next week's cafeteria menu actually has Koobideh kebab! Feeling fancy!");
        Add("با من حرف نزن! من در حال تمرکز کردنم", "Don't talk to me! I am in the middle of intense theoretical concentration.");
        Add("ما از دیشب چادر زده بودیم دم دانشکده که بتونیم ثبت نام کنیم!", "We literally pitched a tent outside the faculty building last night just to register!");
        Add("چند ساعت دیگه باید منتظر ثبت نام بمونیم؟ من 3 ساعته تو صفم", "How many more hours do we have to wait for registration? I've been in this line for 3 hours!");
        Add("چند ساعت دیگه باید منتظر ثبت نام بمونیم؟ من ۳ ساعته تو صفم", "How many more hours do we have to wait for registration? I've been in this line for 3 hours!");
        Add("خیلی خوشحالم بهشتی قبول شدم! دیگه فقط عشق و حال می کنیم.", "I'm so thrilled I got into Beheshti! Now it's just smooth sailing and fun from here.");
        Add("به نظرت تو زنگ تفریح ها می تونیم فوتبال بازی کنیم؟", "Do you think we can play soccer during recess between lectures?");
        Add("راسته می گن دانشگاه اینترنتش نامحدوده؟", "Is it true that campus Wi-Fi has unlimited high-speed bandwidth?");
        Add("این ترم که نمیشه ولی ترم دیگه 24 واحد برمی دارم 7 ترمه دانشگاه رو تموم می کنم.", "Not this semester, but next term I'm enrolling in 24 credits and graduating in 7 semesters flat.");
        Add("این ترم که نمیشه ولی ترم دیگه ۲۴ واحد برمی دارم ۷ ترمه دانشگاه رو تموم می کنم.", "Not this semester, but next term I'm enrolling in 24 credits and graduating in 7 semesters flat.");
        Add("میگن بعضی کلاس هامون داخل پردیس عباس پور برگزار میشه راست میگن؟", "They say some of our lectures are held way over at the Abbaspour campus. Is that true?");
        Add("هعییی اگه فقط یه تست بیشتر زده بودم… الان شریف بودم", "Sigh... if I had just answered one more question correctly on the entrance exam, I'd be at Sharif right now...");
        Add("انجمن علمی خیلییی جای باحالیه", "The Student Scientific Association is such an awesome place!");
        Add("اگه می خوای توی انجمن عضو شی، باید توی انتخاباتش رای بیاری", "If you want to join the association board, you need to campaign and win the student elections.");
        Add("اینجا تو گیم‌لب تا یه باگ رو درست می‌کنی، سه تا دیگه پیدا می‌کنی!", "In the Game Lab, fixing one bug just means finding three more.");
        Add("برای اینکه بیای داخل گیم لب باید ترم 2 پروژه گیم برداری", "To get access to the Game Lab, you have to take the Game Project in semester 2.");
        Add("برای اینکه بیای داخل گیم لب باید ترم ۲ پروژه گیم برداری", "To get access to the Game Lab, you have to take the Game Project in semester 2.");
        Add("چطوری تونستی بیای اینجا؟ مگه درش اثر انگشت نمی خواد؟", "How did you even get in here? Doesn't this lab door require biometric fingerprint access?");
        Add("انجمن ما برقیا رو دیدی ؟", "Have you checked out our Electrical Engineering association lounge?");
        Add("میدونستی مهندسی پزشکی هم انجمن داره؟", "Did you know Biomedical Engineering has its own student association too?");
        Add("ببخشید من ارائه دارم نمی تونم صحبت کنم", "Sorry, I have a presentation starting in five minutes, I can't talk!");
        Add("اهلا و سهلا! انا دانشجوی الاتباع", "Ahlan wa Sahlan! Greetings, I am an international student.");
        Add("زوجی یا فرد؟ من با گروه زوج حرفی ندارم", "Are you even or odd cohort? I don't speak to even-group people.");
        Add("هرکاری می کنی ترم2 پروژه گیم برندار", "Whatever you do, do NOT pick the game project in term 2!");
        Add("هرکاری می کنی ترم۲ پروژه گیم برندار", "Whatever you do, do NOT pick the game project in term 2!");
        Add("بححح ترمکی هستی؟ قدر ترم 1 رو بدون", "Well, well, a fresh freshman? Cherish your first semester, rookie!");
        Add("بححح ترمکی هستی؟ قدر ترم ۱ رو بدون", "Well, well, a fresh freshman? Cherish your first semester, rookie!");
        Add("زوجی؟ من از فردی جماعت خوشم نمیاد", "You're from the even cohort? I can't stand the odd-group folks.");
        Add("کتابخونه طبقه بالاعه", "The library is on the upper floor.");
        Add("کتابخونه طبقه پایینه ها", "The library is on the lower floor, you know.");
        Add("48 ساعته که نخوابیدم امیدوارم پروژه رو تمدید بزنه", "I haven't slept in 48 hours. I pray the professor extends the project deadline!");
        Add("۴۸ ساعته که نخوابیدم امیدوارم پروژه رو تمدید بزنه", "I haven't slept in 48 hours. I pray the professor extends the project deadline!");
        Add("ترمکی هستی؟ می دونم سخته ولی سعی کن بالانس رو نگه داری", "Freshman, huh? I know it's overwhelming, but try to maintain a healthy study-life balance.");
        Add("بهشتی سریع سرد میشه لباس بپوش جوون", "The mountain breeze at Beheshti gets freezing fast—bundle up, rookie!");
        Add("مشاور کنکور فریبم داد، لیسانس عذابم می دهد، از فوق لیسانس وحشت دارم.", "My college counselor deceived me, my Bachelor's is pure torment, and I'm terrified of grad school.");
        Add("این طبقه فقط اتاق اساتیده با کی کار داری؟", "This entire floor is faculty offices. Which professor are you looking for?");
        Add("گم شدی کوچولو؟", "Lost your way, kiddo?");
        Add("ببخشید دانشکده شیمی همینجاس؟", "Excuse me, is this the Chemistry faculty?");
        Add("آروم حرف بزن", "Keep your voice down!");
        Add("هیس!!!", "Shhh!!!");
        Add("هیس! آروم حرف بزن", "Shhh! Keep your voice down!");
        Add("زود بجنب یه میز که پریز داره پیدا کن تا همشون پر نشده", "Hurry up! Grab a study table with a power outlet before they're all taken!");
        Add("ببخشید من کار دارم", "Sorry, I'm quite busy right now.");
        Add("من 21 واحد گرفتم می خوام یه 3 واحد دیگه بزنم رند شه.", "I enrolled in 21 credits; I might just add 3 more so it rounds out to 24.");
        Add("من ۲۱ واحد گرفتم می خوام یه ۳ واحد دیگه بزنم رند شه.", "I enrolled in 21 credits; I might just add 3 more so it rounds out to 24.");
        Add("حتما بخش اخبار رو بخون!", "Make sure to read the campus news column!");
        Add("تاحالا نشریه پیکسل رو خوندی ؟", "Have you ever read the Pixel student magazine?");
        Add("واقعا هوای بهشتی تکه!", "The air up here on the Beheshti mountain is truly unparalleled!");
        Add("پشت دانشگاه هم جای دنجیه مگه نه؟", "The backyard spot behind the faculty is so cozy, right?");
        Add("به به ورودی جدید از کدوم شهر اومدی ؟", "Welcome, new student! Which city did you move here from?");
        Add("جدا این دانشگاه رو برا ادما ساختن؟ بز کوهی هم اینجا کم میاره", "Was this campus built for humans? Even a mountain goat would run out of breath climbing these hills!");
        Add("من پشت سایت کمین کرده بودم وقتی سایت باز شد نوشت نشست شما به پایان رسیده:(", "I was camping on the portal, but the second it opened, it gave me: 'Your session has expired' :(");
        Add("دیشب خواب دیدم 17 واحد دارم، همونجا فهمیدم دارم خواب می بینم", "Last night I dreamt I successfully registered for 17 credits; that's how I instantly knew I was dreaming.");
        Add("دیشب خواب دیدم ۱۷ واحد دارم، همونجا فهمیدم دارم خواب می بینم", "Last night I dreamt I successfully registered for 17 credits; that's how I instantly knew I was dreaming.");
        Add("بابا من کلا 3 واحد دارم الان باید چیکار کنم؟", "Man, I only managed to register for 3 credits! What am I supposed to do now?!");
        Add("بابا من کلا ۳ واحد دارم الان باید چیکار کنم؟", "Man, I only managed to register for 3 credits! What am I supposed to do now?!");
        Add("ببین ترمکی جان، چیزی به نام انتخاب واحد نداریم همش انتصاب واحده", "Listen freshman, there's no such thing as 'course selection'—it's strictly 'course imposition'!");
        Add("دلم برای مدرسه که برنامه هفتگی می دادن تنگ شده", "I actually miss high school when they just handed us a pre-made weekly schedule.");
        Add("آقا این جبر خطی ما چی شد؟87!", "Hey, what happened to our linear algebra class?");
        Add("آقا این جبر خطی ما چی شد؟۸۷!", "Hey, what happened to our linear algebra class?");
        Add("حاجی ساعت 12 ددلاین دارم هنوز یه سوال هم حل نکردم", "Bro, my assignment is due at midnight and I haven't solved a single question yet!");
        Add("حاجی ساعت ۱۲ ددلاین دارم هنوز یه سوال هم حل نکردم", "Bro, my assignment is due at midnight and I haven't solved a single question yet!");
        Add("اینجا فقط تا ساعت 15 بازه", "The computer lab is only open until 3:00 PM.");
        Add("اینجا فقط تا ساعت ۱۵ بازه", "The computer lab is only open until 3:00 PM.");
        Add("ای بابا اینترنت دانشگاه هم که فیلتره", "Come on, even the university Wi-Fi is heavily filtered!");
        Add("واییییی از دست نت این دانشگاه خیلی کنده.", "Ugh, this campus network is excruciatingly slow!");

        // ==========================================
        // 16. Easter Egg, Bamdad & Missing NPC Dialogues
        // ==========================================
        Add("حاجی عجب میمی زدن از بازیمون واقعا دمشون گرم کاش میدونستم کی این میمارو میزنه به بامداد مشکوکم واقعا فک کنم بچه رو برده پشت دانشکده یه هوایی بخوره",
            "Man, the meme they made about our game was hilarious—huge props to them! I wish I knew who runs those memes. Honestly, I suspect Bamdad; I think he took the baby behind the faculty for some fresh air.");
        Add("حاجی عجب میمی زدن از بازیمون! واقعا دمشون گرم؛ کاش میدونستم کی این میمارو میزنه. (به بامداد مشکوکم واقعا. فک کنم بچه رو برده پشت دانشکده یه هوایی بخوره)",
            "Man, the meme they made about our game was hilarious! Huge props to them; I wish I knew who runs those memes.\n(Honestly, I suspect Bamdad. I think he took the baby behind the faculty for some fresh air.)");
        Add("بخشید دستم بنده دارم شلم میزنم مخصوصا با این عادی نشستم بازی بلد نیست باید تمرکز کنم اگه سوالی دارین به این آیدی @M84N_9248 پیام بدین",
            "Sorry, my hands are full playing Shelem—especially sitting with this guy who doesn't know how to play, I really need to focus! If you have any questions, message @M84N_9248.");
        Add("بخشید دستم بنده دارم شلم میزنم مخصوصا با این هادی نشستم بازی بلد نیست باید تمرکز کنم اگه سوالی دارین به این آیدی @M84N_9248 پیام بدین",
            "Sorry, my hands are full playing Shelem—especially sitting with Hadi here, who doesn't know how to play, so I really need to focus! If you have any questions, message @M84N_9248.");
        Add("بخشید دستم بنده دارم شلم میزنم؛ مخصوصا با این هادی نشستم بازی بلد نیست باید تمرکز کنم. (اگه سوالی دارین به این آیدی @M84N_9248 پیام بدین)",
            "Sorry, my hands are full playing Shelem—especially sitting with Hadi here, who doesn't know how to play, so I really need to focus.\n(If you have any questions, message @M84N_9248.)");
        Add("خیلی دوست دارم بدونم تو طبقه مخفی آسانسور چیه تو چطور ؟ برو طبقه پایین امیرحسین جلو گیم لب یه چیزایی میدونه",
            "I'm dying to know what's on the elevator's secret floor—aren't you? Go downstairs; Amirhossein in front of the Game Lab knows something about it.");
        Add("خیلی دوست دارم بدونم تو طبقه مخفی آسانسور چیه! تو چطور ؟ (برو طبقه پایین امیرحسین جلو گیم لب یه چیزایی میدونه)",
            "I'm dying to know what's on the elevator's secret floor! Aren't you?\n(Go downstairs—Amirhossein in front of the Game Lab knows something about it.)");
        Add("برای ذخیره کردن بازی باید بری دستشویی (یادت نره سیفون بکشی)",
            "To save the game, you have to go to the restroom (don't forget to flush!).");
        Add("هر زمان میخواستی بازی رو سیو کنی برو دستشویی فقط یادت نره حتما سیفون بکشی!",
            "Whenever you want to save the game, head to the restroom—just don't forget to flush!");
        Add("هر زمان میخواستی بازی رو سیو کنی برو دستشویی. (فقط یادت نره حتما سیفون بکشی)!",
            "Whenever you want to save the game, head to the restroom.\n(Just don't forget to flush)!");
        Add("دیگه مثل بچه های کامپیوتر 403 بهشتی نمیاد میتونی بری از مهدی هم بپرسی البته معمولا دانشگاه نمیاد فک کنم بیرونه",
            "They don't make them like the 403 Beheshti CS cohort anymore. You can go ask Mehdi too—though he usually skips campus, I think he's outside.");
        Add("واقعا دیگه مثل بچه های کامپیوتر 403 بهشتی نمیاد. قبول نداری ؟ (میتونی بری از مهدی هم بپرسی. البته معمولا دانشکده نمیاد فک کنم بیرونه)",
            "Seriously, they don't make them like the 403 Beheshti CS cohort anymore. Don't you agree?\n(You can go ask Mehdi too. Though he usually skips the faculty—I think he's outside.)");
        Add("یادش بخیر زمانی که این میمارو میزدن این بچه مچه ها نبودن که دهن مارو سرویس کنن یادش بخیر دم ادمیناش گرم واقعا مطمئنم ماهان می‌دونه کین ولی نمیگه میتونی کنار انجمن طبقه پایین پیداش کنی",
            "Good old days—back when they made those memes, these rookies weren't around driving us crazy. Huge props to the admins! I'm sure Mahan knows who they are but won't tell. You can find him next to the Student Association downstairs.");
        Add("یادش بخیر زمانی که این میمارو میفرستادن این بچه مچه ها نبودن که دهن مارو سرویس کنن. دم ادمیناش گرم واقعا! (مطمئنم ماهان می‌دونه کین ولی نمیگه میتونی کنار انجمن طبقه پایین پیداش کنی)",
            "Good old days—back when they used to post these memes, these rookies weren't around driving us crazy. Huge props to the admins, seriously!\n(I'm sure Mahan knows who they are but won't tell; you can find him next to the Student Association downstairs.)");
        Add("چنل میم 403 رو دیدی همیشه دلم میخواست بدونم ادمیناش کین کاش منم بودم میخوای برو یه چک بکن @CE_1403_meme فک کنم یکی از ادمیناش سینا باشه احتمالا تو کتابخونه طبقه سه باشه",
            "Have you seen the 403 meme channel? I've always wanted to know who the admins are—wish I were one! Go check it out: @CE_1403_meme. I think one of the admins is Sina; he's probably in the 3rd-floor library.");
        Add("چنل میم 403 رو دیدی!! همیشه دلم میخواست بدونم ادمیناش کین، کاش منم بودم؛ میخوای برو یه چک بکن @CE_1403_meme (فک کنم یکی از ادمیناش سینا باشه احتمالا تو کتابخونه طبقه سه داره درس میخونه)",
            "Have you seen the 403 meme channel?!! I've always wanted to know who the admins are—wish I were one; go check it out:\n@CE_1403_meme\n(I think one of the admins is Sina; he's probably studying in the 3rd-floor library.)");
        Add("اگه حوصله ت سررفته میتونی بری تو CE meme 1403 بگردی میماشون شاهکاره @CE_1403_meme",
            "If you're bored, you can scroll through CE meme 1403—their memes are masterpieces! @CE_1403_meme");
        Add("اگه حوصله ت سررفته میتونی بری تو CE meme 1403 بگردی میماشون شاهکاره",
            "If you're bored, you can scroll through CE meme 1403—their memes are masterpieces!");
        Add("اینجا تو گیم‌ لب تا یه باگ رو درست می‌کنی، سه تا دیگه پیدا می‌کنی!",
            "In the Game Lab, fixing one bug just means finding three more.");
        Add("خجالت نمیکشی هنوز به این آیدی @M84N_9248 پیام ندادی",
            "Aren't you ashamed you still haven't messaged @M84N_9248?");
        Add("تو هم افسانه م.م و م.ف رو شنیدی یا نه ؟",
            "Have you heard the legend of M.M. and M.F. too?");
        Add("بابا ما خودمون هم این طبقه رو نمیریم ولکن ناموسا !",
            "Come on, even we don't go to this floor—seriously, let it go!");
        Add("آفرین، باهوشیاا حالا عکس اینجا رو بفرست برای ایدی @M84N_9248",
            "Well done, smartypants! Now send a screenshot of this spot to @M84N_9248.");
        Add("آفرین، باهوشیا! حالا عکس اینجا و بفرست برای ماهان (اونقدر باهوش نبودی که آیدی شو سیو کنی نه؟ :)",
            "Well done, smartypants! Now send a screenshot of this spot to Mahan.\n(You weren't smart enough to save his ID, huh? :)");
        Add("ممد فرهادی دم در دانشکده است میتونی ازش کمک بگیری",
            "Mamad Farhadi is at the faculty entrance—you can ask him for help.");
        Add("محمد فرهادی", "Mohammad Farhadi");
        Add("امیرحسین علی پور", "Amirhossein Alipour");
        Add("مهدی افشاری", "Mehdi Afshari");
        Add("سینا رحیمی", "Sina Rahimi");
        Add("بامداد رشیدی", "Bamdad Rashidi");
        Add("ماهان مهدیان", "Mahan Mahdian");
        Add("اشتباه زدی", "Wrong code!");
        Add("متن تست", "Placeholder text");
        Add("بازگشت", "Back");

        // ==========================================
        // 17. Amoozesh Prefab Variant Lines
        // ==========================================
        Add("هر کدوم از مدارک دست یکی از اساتیده،برو پیش هر کدوم از اساتید، مدارکت رو بگیر و بیارشون",
            "Each missing document is held by a professor. Go track them down, get their signatures, and bring them back.");
        Add("چی؟ هان؟ آها برگشتی؟", "Huh? What? Oh, you're back?");
        Add("خواب بودین؟ :|", "Were you asleep? :|");
        Add("نه بابا داشتم… گلومو صاف می کردم", "No way, I was just... clearing my throat.");
        Add("آهان،صحیح.", "Ah, right, sure.");
        Add("باشه حالا پرو نشو دیگه.", "Alright, don't get cheeky now.");
        Add("چشم، حالا کجا باید برم؟", "Okay, where should I go next?");
        Add("برای مدرک سوم باید برید پیش دکتر شکفته، ایشون اکثرا داخل دفترشون در طبقه دو هستن.",
            "For your third document, go see Dr. Shekofteh. He's usually in his office on the 2nd floor.");
        Add("استاد بعدی… دکتر صفایی که در کلاس 116 هستند.",
            "The next professor is Dr. Safaei. He is currently in Room 116.");
        Add("بعدی استاد اسقایی، در کلاس112 مشغول تدریس هستن.",
            "Next is Professor Asghaei. He is lecturing in Room 112.");
        Add("دستم خورد همه مدارکتو اشتباهی پاک کردم حالا باید همشواز اول بگیری",
            "My hand slipped and I accidentally deleted all your records. You'll have to get them all signed from scratch.");
        Add("چرا یه راه دیگه هست… ببین داخل کتابخونه بایگانی مدارک هست برو اونجا",
            "Well, there is an alternative... Head over to the library archives—go there.");
    }
}
