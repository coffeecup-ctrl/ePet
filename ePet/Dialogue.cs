using System;
using System.Collections.Generic;

namespace EPet;

/// <summary>Picks a short line that fits the time of day, the weather and the user's own phrases.</summary>
public static class Dialogue
{
    private static readonly string[] Morning =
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
    };

    private static readonly string[] Day =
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
    };

    private static readonly string[] Evening =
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
    };

    private static readonly string[] Night =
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
    };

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

    private static string[] Greeting(DateTime now) => now.Hour switch
    {
        >= 5 and < 12 => Morning,
        >= 12 and < 18 => Day,
        >= 18 and < 23 => Evening,
        _ => Night,
    };

    // ------------------------------------------------------------------ weather

    private static string WeatherLine(WeatherSnapshot weather)
    {
        var temp = weather.Temperature.HasValue
            ? $"{Math.Round(weather.Temperature.Value):0}°"
            : null;

        switch (weather.Kind)
        {
            case "clear":
                if (!weather.IsDay)
                    return Pick(new[]
                    {
                        "Ночью на небе звёзды.",
                        "Небо ясное, звёзды видны.",
                        "Тихо и ясно.",
                        "Ночь ясная, воздух свежий.",
                    });

                if (weather.Temperature is >= 27)
                    return Pick(new[]
                    {
                        $"Жара {temp}, пей больше воды.",
                        $"На улице {temp}. Не забудь про воду.",
                        $"Пекло, {temp}. Лучше в тень.",
                    });

                if (weather.Temperature is <= -10)
                    return Pick(new[]
                    {
                        $"Мороз {temp}. Одевайся теплее!",
                        $"На улице {temp}, береги нос.",
                        $"Холодно: {temp}. Шарф не забудь.",
                    });

                return temp != null
                    ? Pick(new[]
                    {
                        $"На улице солнечно, {temp}.",
                        $"Солнце и {temp}. Хорошая погода.",
                        $"Ясно, {temp}.",
                        $"На небе ни облачка, {temp}.",
                        $"Светит солнце, {temp}. Гулять так гулять.",
                    })
                    : Pick(new[]
                    {
                        "На улице солнечно.",
                        "Солнце. Хорошая погода.",
                        "Ясно. Небо чистое.",
                        "Солнечно. Можно гулять подольше.",
                    });

            case "rain":
                return temp != null
                    ? Pick(new[]
                    {
                        $"Дождь, {temp}. Возьми зонт.",
                        $"На улице дождь и {temp}.",
                        $"Льёт как из ведра, {temp}.",
                        $"Дождь не помеха, но зонт возьми. {temp}.",
                    })
                    : Pick(new[]
                    {
                        "На улице дождь — возьми зонт.",
                        "Дождь. Лучше не забыть зонт.",
                        "Мокро. Зонт пригодится.",
                    });

            case "drizzle":
                return Pick(new[]
                {
                    "Моросит дождь, лучше взять зонт.",
                    "Мелкий дождь. Куртка не помешает.",
                    "Сыро и моросит.",
                });

            case "snow":
                return temp != null
                    ? Pick(new[]
                    {
                        $"Снег, {temp}. Одевайся теплее!",
                        $"На улице снег и {temp}.",
                        $"Снежок, {temp}. Шапку не забудь.",
                        $"Всё в снегу, {temp}. Осторожно на дороге.",
                    })
                    : Pick(new[]
                    {
                        "На улице снег. Одевайся теплее!",
                        "Снег. Шапка и перчатки не помешают.",
                        "Снежно. Смотри под ноги.",
                    });

            case "fog":
                return Pick(new[]
                {
                    "Туман — будь осторожен на улице.",
                    "На улице туман, видно плохо.",
                    "Туманно. Не спеши по дороге.",
                });

            case "thunder":
                return Pick(new[]
                {
                    "Гроза! Лучше остаться дома.",
                    "Гром и молнии. Переждём?",
                    "Гроза на улице — сиди дома.",
                });

            default:
                return temp != null
                    ? Pick(new[]
                    {
                        $"Пасмурно, {temp}.",
                        $"Облачно и {temp}.",
                        $"Серое небо, {temp}.",
                        $"На улице {temp}, облачно.",
                    })
                    : Pick(new[]
                    {
                        "Небо затянуто облаками.",
                        "Пасмурно. Солнца не видно.",
                        "Облачно, но гулять можно.",
                    });
        }
    }
}
