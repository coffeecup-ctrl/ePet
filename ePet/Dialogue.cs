using System;
using System.Collections.Generic;

namespace EPet;

/// <summary>Picks a short line that fits the time of day, weather and language.</summary>
public static class Dialogue
{
    private static string _last = "";

    public static string For(PetModel pet, WeatherSnapshot weather, AppSettings settings)
    {
        settings ??= new AppSettings();
        var own = OwnPhrases(settings);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var text = Compose(own, weather, settings);
            if (!string.Equals(text, _last, StringComparison.Ordinal))
            {
                _last = text;
                return text;
            }
        }

        var fallback = Compose(own, weather, settings);
        _last = fallback;
        return fallback;
    }

    private static string Compose(List<string> own, WeatherSnapshot weather, AppSettings settings)
    {
        string line;
        var fromUser = own.Count > 0 && Chance(settings.CustomPhraseChance);

        if (fromUser)
        {
            line = Pick(own);
        }
        else
        {
            line = Pick(Greeting(DateTime.Now));

            if (weather is { Ok: true } && Chance(settings.WeatherChance))
            {
                var extra = WeatherLine(weather);
                if (!string.IsNullOrEmpty(extra))
                    line = line.Length == 0 ? extra : line + " " + extra;
            }
        }

        return line;
    }

    private static List<string> OwnPhrases(AppSettings settings)
    {
        var result = new List<string>();
        var source = settings.CustomPhrases;
        if (source == null) return result;

        foreach (var raw in source)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            foreach (var part in raw.Split('\n'))
            {
                var line = part.Trim();
                if (line.Length > 0) result.Add(line);
            }
        }

        return result;
    }

    private static bool Chance(int percent) =>
        percent > 0 && Random.Shared.Next(100) < Math.Min(100, percent);

    private static string Pick(string[] options) => options[Random.Shared.Next(options.Length)];
    private static string Pick(List<string> options) => options[Random.Shared.Next(options.Count)];

    private static string[] Greeting(DateTime now)
    {
        var part = now.Hour switch
        {
            >= 5 and < 12 => "morning",
            >= 12 and < 18 => "day",
            >= 18 and < 23 => "evening",
            _ => "night",
        };
        return Lines[Localization.Code + "." + part];
    }

    // ------------------------------------------------------------------ weather

    private static string WeatherLine(WeatherSnapshot weather)
    {
        var temp = weather.Temperature.HasValue
            ? $"{Math.Round(weather.Temperature.Value):0}°"
            : null;
        var code = Localization.Code;

        string Key(string name) => code + "." + name;
        string PickW(string name, params object[] args)
        {
            var lines = Lines[Key(name)];
            var text = Pick(lines);
            return args.Length == 0 ? text : string.Format(Localization.Culture, text, args);
        }

        switch (weather.Kind)
        {
            case "clear":
                if (!weather.IsDay) return PickW("clear.night");
                if (weather.Temperature is >= 27) return PickW("clear.hot", temp);
                if (weather.Temperature is <= -10) return PickW("clear.cold", temp);
                return temp != null ? PickW("clear.temp", temp) : PickW("clear.noTemp");
            case "rain":
                return temp != null ? PickW("rain.temp", temp) : PickW("rain.noTemp");
            case "drizzle":
                return PickW("drizzle");
            case "snow":
                return temp != null ? PickW("snow.temp", temp) : PickW("snow.noTemp");
            case "fog":
                return PickW("fog");
            case "thunder":
                return PickW("thunder");
            default:
                return temp != null ? PickW("cloudy.temp", temp) : PickW("cloudy.noTemp");
        }
    }

    private static readonly Dictionary<string, string[]> Lines = new()
    {
        ["ru.morning"] = new[]
        {
            "Доброе утро!",
            "Утро! Я уже проснулся.",
            "С добрым утром. Как спалось?",
            "Новый день — новые прогулки.",
            "Просыпайся, день начинается.",
            "Доброе утро. Я на месте.",
            "Кофе — тебе, прогулка — мне.",
            "Солнце встало, и я тоже.",
            "Утренний патруль рабочего стола начат.",
            "Кто рано встаёт, тому весь день гулять.",
            "Доброе утро! План на день уже есть?",
            "Я уж думал, ты не проснёшься.",
            "Утро — самое время размяться.",
            "С первым лучом! Как настроение?",
            "Утро доброе. Что сегодня делаем?",
            "Потянись, и я потянусь.",
        },
        ["ru.day"] = new[]
        {
            "Привет! Я на прогулке.",
            "Добрый день!",
            "Как дела?",
            "Я тут гуляю по рабочему столу.",
            "День в разгаре, а я всё гуляю.",
            "Не забудь размяться.",
            "Ты работаешь — я патрулирую.",
            "Обеденный перерыв не скоро?",
            "Всё под контролем. Я слежу.",
            "Хорошего дня!",
            "Я не мешаю? Я тихо.",
            "Полдень — время подвигаться.",
            "Работа работой, а прогулка по расписанию.",
            "День идёт, всё идёт.",
            "Как продвигаются дела?",
            "Я на посту. Или на прогулке — не помню.",
        },
        ["ru.evening"] = new[]
        {
            "Добрый вечер.",
            "Вечер — лучшее время для прогулки.",
            "Уже вечереет.",
            "День почти закончился.",
            "Как прошёл день?",
            "Пора немного отдохнуть.",
            "Вечерний патруль начат.",
            "Закат красивый, если выглянуть.",
            "Ещё немного — и можно отдыхать.",
            "Добрый вечер! Что нового?",
            "Вечер — моё любимое время.",
            "Ты сегодня хорошо потрудился.",
            "Сумерки, тишина, я гуляю.",
            "Вечером даже рабочий стол уютнее.",
            "День закрывается, а я всё гуляю.",
            "Может, сделаем паузу?",
        },
        ["ru.night"] = new[]
        {
            "Уже глубокая ночь. Пора спать.",
            "Тихо... только я не сплю.",
            "Ночью особенно уютно.",
            "Не забудь отдохнуть.",
            "Ночь на дворе. Может, спать?",
            "Я охраняю рабочий стол.",
            "Тихо! Я на ночном дежурстве.",
            "Глаза слипаются, а я гуляю.",
            "Ночная прогулка — лучшая.",
            "Пора бы и честь знать.",
            "Не сиди допоздна.",
            "Звёзды видно? Мне — нет, я низко.",
            "Ночь. Самое время для тишины.",
            "Сладких снов, когда решишься.",
            "Я послежу за порядком. Иди спать.",
            "Ночью даже курсор двигается тише.",
        },
        ["en.morning"] = new[]
        {
            "Good morning!",
            "Morning! I'm already up.",
            "Good morning. How did you sleep?",
            "A new day — a new walk.",
            "Wake up, the day is starting.",
            "Good morning. I'm right here.",
            "Coffee for you, a walk for me.",
            "The sun is up, and so am I.",
            "Morning desk patrol has begun.",
            "Early bird gets the whole day to stroll.",
            "Good morning! Got a plan for today?",
            "I thought you'd never wake up.",
            "Morning is the best time to stretch.",
            "First light! How are you feeling?",
            "Good morning. What are we doing today?",
            "Stretch, and I'll stretch too.",
        },
        ["en.day"] = new[]
        {
            "Hi! I'm out for a walk.",
            "Good afternoon!",
            "How's it going?",
            "I'm patrolling the desktop.",
            "Midday and I'm still walking.",
            "Don't forget to stretch.",
            "You work — I patrol.",
            "Lunch break soon?",
            "All under control. I'm watching.",
            "Have a great day!",
            "Am I in the way? I'll be quiet.",
            "Noon — time to move a little.",
            "Work is work, but the walk is on schedule.",
            "The day goes on, and so do I.",
            "How's progress?",
            "I'm on duty. Or on a walk — I forget.",
        },
        ["en.evening"] = new[]
        {
            "Good evening.",
            "Evening is the best time for a walk.",
            "It's getting late in the day.",
            "The day is almost over.",
            "How was your day?",
            "Time to relax a bit.",
            "Evening patrol has begun.",
            "The sunset is pretty, if you look.",
            "A little more and we can rest.",
            "Good evening! What's new?",
            "Evening is my favorite time.",
            "You worked hard today.",
            "Twilight, quiet, and me walking.",
            "Even the desktop feels cozier at night.",
            "The day is closing, and I'm still walking.",
            "How about a break?",
        },
        ["en.night"] = new[]
        {
            "Late night. Time to sleep.",
            "Quiet... except I'm still awake.",
            "Nights are especially cozy.",
            "Don't forget to rest.",
            "It's night. Maybe sleep?",
            "I'm guarding the desktop.",
            "Quiet! Night duty.",
            "Eyes heavy, but I keep walking.",
            "Night walks are the best.",
            "Time to call it a day.",
            "Don't stay up too late.",
            "See the stars? I can't, I'm too low.",
            "Night. Perfect for silence.",
            "Sweet dreams when you're ready.",
            "I'll keep watch. You go to bed.",
            "Even the cursor moves quieter at night.",
        },
        ["ja.morning"] = new[]
        {
            "おはよう！ゆき、今日も元気にスタートだよ～。",
            "朝だ！ゆきはもう起きてるよ。",
            "おはよう～。よく眠れた？",
            "新しい一日、新しい散歩コースだね。",
            "起きて起きて、お日さまが昇ってるよ！",
            "おはよう。ゆき、もうここにいるよ。",
            "コーヒーはあなた、散歩はゆきの担当ね。",
            "太陽が出たから、ゆきも出たよ。",
            "朝のデスクトップパトロール、開始します。",
            "早起きは三文の徳、散歩はゆきの徳。",
            "おはよう！今日の予定、もう決まってる？",
            "やっと起きたね、待ってたよ。",
            "朝はストレッチするのにいい時間だね。",
            "一番光が差したよ。機嫌はいかが？",
            "おはよう。今日は何をする？",
            "伸びをして、ゆきも伸びるよ～。",
        },
        ["ja.day"] = new[]
        {
            "こんにちは！ゆき、散歩中だよ。",
            "こんにちは～！",
            "元気？",
            "デスクトップを歩き回ってるよ。",
            "日中なのに、まだ歩いてるゆきです。",
            "ちょっと伸びをしたほうがいいよ。",
            "あなたは仕事、ゆきはパトロール。",
            "お昼休み、まだ？",
            "大丈夫、ゆきが見てるから。",
            "良い一日を！",
            "邪魔してる？ゆき、静かにしてるよ。",
            "お昼だ、ちょっと動こうか。",
            "仕事は仕事、散歩は散歩、予定通りね。",
            "日が進む、ゆきも進む。",
            "進捗どう？",
            "当番中…かと思ったら散歩中だった。",
        },
        ["ja.evening"] = new[]
        {
            "こんばんは。",
            "夕方は散歩に一番いい時間だね。",
            "もう夕暮れだよ。",
            "一日も終わりに近づいてるね。",
            "今日はどうだった？",
            "ちょっと休んだほうがいいよ。",
            "夕のパトロール、始めます。",
            "窓の外、夕日がきれいだよ。",
            "あと少しでゆっくりできるね。",
            "こんばんは！何か新しいことあった？",
            "夕方がゆきの好きな時間なんだ。",
            "今日もよく働いたね。",
            "夕暮れ、静けさ、そしてゆきの散歩。",
            "夜のデスクトップはなんだか居心地いいね。",
            "一日が終わるのに、ゆきはまだ歩いてる。",
            "ちょっと休憩しない？",
        },
        ["ja.night"] = new[]
        {
            "夜遅いよ。そろそろ寝よう。",
            "しーん…ゆきだけ起きてる。",
            "夜はなんだか特別だね。",
            "休むのを忘れないでね。",
            "夜だよ、眠ったら？",
            "ゆき、デスクトップを見張ってるよ。",
            "静かに！夜の当番中。",
            "目が重いのに、まだ歩いちゃう。",
            "夜の散歩が一番好き。",
            "そろそろ切り上げようか。",
            "夜更かしはダメだよ。",
            "星見える？ゆきは低いから見えないや。",
            "夜、静かなのがいいね。",
            "準備ができたら、おやすみなさい。",
            "ゆきが見張ってるから、あなたは寝てね。",
            "夜はカーソルまで静かに動くね。",
        },
        ["ru.clear.night"] = new[]
        {
            "Ночью на небе звёзды.",
            "Небо ясное, звёзды видны.",
            "Тихо и ясно.",
            "Ночь ясная, воздух свежий.",
        },
        ["en.clear.night"] = new[]
        {
            "Stars in the night sky.",
            "Clear sky, stars visible.",
            "Quiet and clear.",
            "Clear night, fresh air.",
        },
        ["ja.clear.night"] = new[]
        {
            "夜空に星が光ってるよ。",
            "空が澄んでて星が見える。",
            "静かでクリアな夜。",
            "星空きれい、空気も爽やか。",
        },
        ["ru.clear.hot"] = new[]
        {
            "Жара {0}, пей больше воды.",
            "На улице {0}. Не забудь про воду.",
            "Пекло, {0}. Лучше в тень.",
        },
        ["en.clear.hot"] = new[]
        {
            "It's {0}, hot. Drink more water.",
            "{0} outside. Don't forget water.",
            "Scorching, {0}. Find some shade.",
        },
        ["ja.clear.hot"] = new[]
        {
            "{0}だよ、暑いから水を飲んでね。",
            "外は{0}。水分補給を忘れずに。",
            "焼けつく{0}、日陰へ行こう。",
        },
        ["ru.clear.cold"] = new[]
        {
            "Мороз {0}. Одевайся теплее!",
            "На улице {0}, береги нос.",
            "Холодно: {0}. Шарф не забудь.",
        },
        ["en.clear.cold"] = new[]
        {
            "Frost {0}. Dress warm!",
            "{0} outside, mind your nose.",
            "Cold: {0}. Don't forget a scarf.",
        },
        ["ja.clear.cold"] = new[]
        {
            "{0}の寒さだよ。暖かくしてね！",
            "外は{0}、鼻を守って。",
            "寒い:{0}。マフラー忘れずに。",
        },
        ["ru.clear.temp"] = new[]
        {
            "На улице солнечно, {0}.",
            "Солнце и {0}. Хорошая погода.",
            "Ясно, {0}.",
            "На небе ни облачка, {0}.",
            "Светит солнце, {0}. Гулять так гулять.",
        },
        ["en.clear.temp"] = new[]
        {
            "Sunny outside, {0}.",
            "Sun and {0}. Nice weather.",
            "Clear, {0}.",
            "Not a cloud, {0}.",
            "Sunshine, {0}. Might as well stroll.",
        },
        ["ja.clear.temp"] = new[]
        {
            "外は晴れ、{0}だよ。",
            "太陽と{0}。いい天気。",
            "晴れてる、{0}。",
            "雲ひとつないよ、{0}。",
            "日がさしてる、{0}。散歩しよう。",
        },
        ["ru.clear.noTemp"] = new[]
        {
            "На улице солнечно.",
            "Солнце. Хорошая погода.",
            "Ясно. Небо чистое.",
            "Солнечно. Можно гулять подольше.",
        },
        ["en.clear.noTemp"] = new[]
        {
            "Sunny outside.",
            "Sun. Nice weather.",
            "Clear. Clean sky.",
            "Sunny. A longer walk is fine.",
        },
        ["ja.clear.noTemp"] = new[]
        {
            "外は晴れだよ。",
            "お日さま、いい天気。",
            "晴れ、空がきれい。",
            "晴れてるから長めの散歩もOK。",
        },
        ["ru.rain.temp"] = new[]
        {
            "Дождь, {0}. Возьми зонт.",
            "На улице дождь и {0}.",
            "Льёт как из ведра, {0}.",
            "Дождь не помеха, но зонт возьми. {0}.",
        },
        ["en.rain.temp"] = new[]
        {
            "Rain, {0}. Take an umbrella.",
            "Rain and {0} outside.",
            "Pouring, {0}.",
            "Rain won't stop us, but take an umbrella. {0}.",
        },
        ["ja.rain.temp"] = new[]
        {
            "雨だよ、{0}。傘を持ってね。",
            "外は雨と{0}。",
            "ざあざあ降ってる、{0}。",
            "雨でも平気、でも傘は持って。{0}。",
        },
        ["ru.rain.noTemp"] = new[]
        {
            "На улице дождь — возьми зонт.",
            "Дождь. Лучше не забыть зонт.",
            "Мокро. Зонт пригодится.",
        },
        ["en.rain.noTemp"] = new[]
        {
            "Rain outside — take an umbrella.",
            "Rain. Don't forget the umbrella.",
            "Wet. An umbrella will help.",
        },
        ["ja.rain.noTemp"] = new[]
        {
            "外は雨、傘を持ってね。",
            "雨だよ。傘を忘れないで。",
            "濡れてる、傘があると便利。",
        },
        ["ru.drizzle"] = new[]
        {
            "Моросит дождь, лучше взять зонт.",
            "Мелкий дождь. Куртка не помешает.",
            "Сыро и моросит.",
        },
        ["en.drizzle"] = new[]
        {
            "Light drizzle, better take an umbrella.",
            "Fine rain. A jacket won't hurt.",
            "Damp and drizzly.",
        },
        ["ja.drizzle"] = new[]
        {
            "霧雨だよ、傘があると安心。",
            "小雨が降ってる。ジャケットもあると良いね。",
            "しめしめした霧雨だね。",
        },
        ["ru.snow.temp"] = new[]
        {
            "Снег, {0}. Одевайся теплее!",
            "На улице снег и {0}.",
            "Снежок, {0}. Шапку не забудь.",
            "Всё в снегу, {0}. Осторожно на дороге.",
        },
        ["en.snow.temp"] = new[]
        {
            "Snow, {0}. Dress warm!",
            "Snow and {0} outside.",
            "Snowflakes, {0}. Hat on!",
            "All covered in snow, {0}. Watch your step.",
        },
        ["ja.snow.temp"] = new[]
        {
            "雪だよ、{0}。暖かくしてね！",
            "外は雪と{0}。",
            "雪が降ってる、{0}。帽子をかぶって。",
            "雪まみれ、{0}。足元に気をつけて。",
        },
        ["ru.snow.noTemp"] = new[]
        {
            "На улице снег. Одевайся теплее!",
            "Снег. Шапка и перчатки не помешают.",
            "Снежно. Смотри под ноги.",
        },
        ["en.snow.noTemp"] = new[]
        {
            "Snow outside. Dress warm!",
            "Snow. A hat and gloves won't hurt.",
            "Snowy. Watch your step.",
        },
        ["ja.snow.noTemp"] = new[]
        {
            "外は雪だよ。暖かくしてね！",
            "雪。帽子と手袋があると良いよ。",
            "雪だ、足元に気をつけて。",
        },
        ["ru.fog"] = new[]
        {
            "Туман — будь осторожен на улице.",
            "На улице туман, видно плохо.",
            "Туманно. Не спеши по дороге.",
        },
        ["en.fog"] = new[]
        {
            "Fog — be careful out there.",
            "Foggy outside, hard to see.",
            "Foggy. Don't rush on the road.",
        },
        ["ja.fog"] = new[]
        {
            "霧だよ、外は気をつけて。",
            "外は霧で見通しが悪い。",
            "霧が出てる、急がずに。",
        },
        ["ru.thunder"] = new[]
        {
            "Гроза! Лучше остаться дома.",
            "Гром и молнии. Переждём?",
            "Гроза на улице — сиди дома.",
        },
        ["en.thunder"] = new[]
        {
            "Thunderstorm! Better stay inside.",
            "Thunder and lightning. Wait it out?",
            "Storm outside — stay in.",
        },
        ["ja.thunder"] = new[]
        {
            "雷雨だよ！家にいたほうがいい。",
            "雷と稲妻、やり過ごそうか？",
            "外は嵐、室内にいてね。",
        },
        ["ru.cloudy.temp"] = new[]
        {
            "Пасмурно, {0}.",
            "Облачно и {0}.",
            "Серое небо, {0}.",
            "На улице {0}, облачно.",
        },
        ["en.cloudy.temp"] = new[]
        {
            "Overcast, {0}.",
            "Cloudy and {0}.",
            "Grey sky, {0}.",
            "{0} outside, cloudy.",
        },
        ["ja.cloudy.temp"] = new[]
        {
            "曇ってる、{0}。",
            "くもりと{0}。",
            "灰色の空、{0}。",
            "外は{0}、くもり。",
        },
        ["ru.cloudy.noTemp"] = new[]
        {
            "Небо затянуто облаками.",
            "Пасмурно. Солнца не видно.",
            "Облачно, но гулять можно.",
        },
        ["en.cloudy.noTemp"] = new[]
        {
            "The sky is covered with clouds.",
            "Overcast. No sun in sight.",
            "Cloudy, but a walk is still fine.",
        },
        ["ja.cloudy.noTemp"] = new[]
        {
            "空が雲に覆われてる。",
            "曇り、太陽が見えない。",
            "くもりだけど散歩はできるよ。",
        },
    };
}
