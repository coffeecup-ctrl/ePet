using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace EPet;

/// <summary>App-wide language. Index 0 = Russian, 1 = English, 2 = Japanese.</summary>
public enum AppLanguage
{
    Russian = 0,
    English = 1,
    Japanese = 2,
}

/// <summary>Singleton string table. XAML binds via {loc:Loc key}; code via Loc.T(key).</summary>
public sealed class Localization : INotifyPropertyChanged
{
    public static Localization Instance { get; } = new();

    private AppLanguage _language = AppLanguage.Russian;

    public AppLanguage Language
    {
        get => _language;
        set
        {
            if (_language == value) return;
            _language = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
            LanguageChanged?.Invoke(value);
        }
    }

    public static string Code => Instance.Language switch
    {
        AppLanguage.English => "en",
        AppLanguage.Japanese => "ja",
        _ => "ru",
    };

    public static event Action<AppLanguage> LanguageChanged;
    public event PropertyChangedEventHandler PropertyChanged;

    public string this[string key]
    {
        get
        {
            if (!Texts.TryGetValue(key, out var values)) return key;
            var i = (int)_language;
            return values[Math.Clamp(i, 0, values.Length - 1)];
        }
    }

    public static string T(string key, params object[] args)
    {
        var text = Instance[key];
        return args is { Length: > 0 } ? string.Format(Culture, text, args) : text;
    }

    public static CultureInfo Culture => Instance.Language switch
    {
        AppLanguage.English => CultureInfo.GetCultureInfo("en-US"),
        AppLanguage.Japanese => CultureInfo.GetCultureInfo("ja-JP"),
        _ => CultureInfo.GetCultureInfo("ru-RU"),
    };

    public static AppLanguage Parse(string code) => code switch
    {
        "en" => AppLanguage.English,
        "ja" => AppLanguage.Japanese,
        _ => AppLanguage.Russian,
    };

    public static void Apply(string code) => Instance.Language = Parse(code);

    private static readonly Dictionary<string, string[]> Texts = new()
    {
        ["app.title"] = new[] { "ePet", "ePet", "ePet" },
        ["common.addPet"] = new[] { "Добавить питомца", "Add a pet", "ペットを追加" },
        ["common.openFolder"] = new[] { "Открыть папку с питомцами", "Open pets folder", "ペットのフォルダーを開く" },
        ["common.settings"] = new[] { "Настройки ePet", "ePet settings", "ePet の設定" },
        ["common.settingsShort"] = new[] { "Настройки…", "Settings…", "設定…" },
        ["common.pets"] = new[] { "ПИТОМЦЫ", "PETS", "ペット" },
        ["common.pause"] = new[] { "Пауза", "Pause", "一時停止" },
        ["common.resume"] = new[] { "Продолжить", "Resume", "再開" },
        ["common.resumeWalk"] = new[] { "Запустить прогулку", "Start walking", "散歩を始める" },
        ["common.hidePets"] = new[] { "Скрыть питомцев", "Hide pets", "ペットを隠す" },
        ["common.showPets"] = new[] { "Показать питомцев", "Show pets", "ペットを表示" },
        ["common.hidePet"] = new[] { "Скрыть питомца", "Hide pet", "ペットを隠す" },
        ["common.petsOnDesktop"] = new[] { "Питомцы на рабочем столе", "Pets on your desktop", "デスクトップのペット" },
        ["common.gettingStarted"] = new[] { "НАЧАЛО РАБОТЫ", "GETTING STARTED", "はじめに" },
        ["common.features"] = new[] { "ВОЗМОЖНОСТИ", "FEATURES", "機能" },
        ["common.tip"] = new[] { "СОВЕТ", "TIP", "ヒント" },
        ["common.behavior"] = new[] { "ПОВЕДЕНИЕ", "BEHAVIOR", "行動" },
        ["common.size"] = new[] { "РАЗМЕР", "SIZE", "サイズ" },
        ["common.speed"] = new[] { "СКОРОСТЬ", "SPEED", "速度" },
        ["common.fineTuning"] = new[] { "Точная настройка…", "Fine-tuning…", "詳細設定…" },
        ["common.fineTuningTip"] = new[] { "Размер, скорость, реплики и погода", "Size, speed, speech and weather", "サイズ・速度・セリフ・天気" },
        ["common.topmost"] = new[] { "Поверх всех окон", "Always on top", "常に最前面" },
        ["common.showOnDesktop"] = new[] { "Показывать на рабочем столе", "Show on desktop", "デスクトップに表示" },
        ["common.rename"] = new[] { "Переименовать", "Rename", "名前を変更" },
        ["common.renameEllipsis"] = new[] { "Переименовать…", "Rename…", "名前を変更…" },
        ["common.duplicate"] = new[] { "Дублировать", "Duplicate", "複製" },
        ["common.delete"] = new[] { "Удалить", "Delete", "削除" },
        ["common.deletePet"] = new[] { "Удалить питомца", "Delete pet", "ペットを削除" },
        ["common.clickOff"] = new[] { "Клики сквозь: выкл", "Click-through: off", "クリック透過: オフ" },
        ["common.clickOn"] = new[] { "Клики сквозь: вкл", "Click-through: on", "クリック透過: オン" },
        ["common.about"] = new[] { "О программе ePet", "About ePet", "ePet について" },
        ["common.walking"] = new[] { "Гуляют", "Walking", "散歩中" },
        ["common.weatherEllipsis"] = new[] { "Погода: …", "Weather: …", "天気: …" },
        ["common.weatherNone"] = new[] { "Погода: нет данных", "Weather: unavailable", "天気: データなし" },
        ["common.petsZero"] = new[] { "0 питомцев", "0 pets", "ペット 0 匹" },
        ["common.petsOne"] = new[] { "1 питомец", "1 pet", "ペット 1 匹" },
        ["common.petsMany"] = new[] { "{0} питомцев", "{0} pets", "ペット {0} 匹" },
        ["common.allFiles"] = new[] { "Все файлы (*.*)|*.*", "All files (*.*)|*.*", "すべてのファイル (*.*)|*.*" },
        ["feature.menu"] = new[] { "•  Правый клик по питомцу — размер, скорость, поведение и другие действия.", "•  Right-click a pet for size, speed, behavior and more.", "•  ペットを右クリックすると、サイズ・速度・行動などを設定できます。" },
        ["feature.drag"] = new[] { "•  Перетаскивание мышью, двойной клик — погладить.", "•  Drag with the mouse; double-click to pet.", "•  ドラッグで移動、ダブルクリックでなでます。" },
        ["feature.modes"] = new[] { "•  Режимы: гулять по экрану, следовать за курсором, стоять на месте.", "•  Modes: roam, follow the cursor, sit still.", "•  モード: 彷徨う・カーソルに追従・その場に留まる。" },
        ["feature.formats"] = new[] { "•  PNG и GIF с прозрачностью выглядят лучше всего.", "•  PNG and GIF with transparency look best.", "•  透明な PNG / GIF がおすすめです。" },
        ["feature.tray"] = new[] { "•  Закрытие окна сворачивает ePet в трей — питомцы продолжают гулять.", "•  Closing the window sends ePet to the tray; pets keep walking.", "•  ウィンドウを閉じてもトレイに移動し、ペットは散歩を続けます。" },
        ["tip.text"] = new[] { "Если включить «Клики сквозь», питомцы перестанут ловить мышь. Вернуть управление можно значком ePet в трее или этой панелью.", "With click-through on, pets stop catching the mouse. Turn it back on from the tray icon or this panel.", "「クリック透過」をオンにするとペットがマウスを捕捉しなくなります。トレイの ePet アイコンかこのパネルで戻せます。" },
        ["common.behaviorHint"] = new[] { "Нажмите, чтобы сменить поведение", "Click to change behavior", "クリックして行動を変更" },
        ["common.detailHint"] = new[] { "Подсказка: правый клик по питомцу на рабочем столе открывает меню с размером, скоростью, поведением и другими действиями.", "Tip: right-click a desktop pet to open its menu with size, speed, behavior and more.", "ヒント: デスクトップのペットを右クリックすると、サイズ・速度・行動などのメニューが開きます。" },
        ["about.text"] = new[] { "ePet 1.3\n\nПитомцы гуляют по рабочему столу поверх других окон.\n\n• Правый клик по питомцу — меню с действиями\n• Перетащите питомца мышью\n• Двойной клик — погладить\n• Питомец говорит с учётом времени и погоды\n\nНастройки и картинки: ", "ePet 1.3\n\nPets walk across your desktop on top of other windows.\n\n• Right-click a pet for an action menu\n• Drag the pet with your mouse\n• Double-click to pet it\n• Speech reacts to time of day and weather\n\nSettings and images: ", "ePet 1.3\n\nペットが他のウィンドウの上を歩き回ります。\n\n• 右クリックでアクションメニュー\n• マウスでドラッグして移動\n• ダブルクリックでなでる\n• セリフは時間と天気に反応します\n\n設定と画像: " },
        ["common.weatherFormat"] = new[] { "Погода: {0}, {1}", "Weather: {0}, {1}", "天気: {0}, {1}" },
        ["common.renameTitle"] = new[] { "Переименовать питомца", "Rename pet", "ペットの名前を変更" },
        ["common.deleteAsk"] = new[] { "Удалить «{0}»?", "Delete \"{0}\"?", "「{0}」を削除しますか？" },
        ["settings.title"] = new[] { "Настройки", "Settings", "設定" },
        ["settings.subtitle"] = new[] { "Тонкая настройка питомцев, реплик, меню и поведения", "Fine-tune pets, speech, menus and behavior", "ペット・セリフ・メニュー・行動の詳細設定" },
        ["settings.pet"] = new[] { "ПИТОМЕЦ", "PET", "ペット" },
        ["settings.speech"] = new[] { "РЕПЛИКИ", "SPEECH", "セリフ" },
        ["settings.custom"] = new[] { "СВОИ ФРАЗЫ", "CUSTOM PHRASES", "オリジナルフレーズ" },
        ["settings.menuGroup"] = new[] { "МЕНЮ (ПРАВЫЙ КЛИК)", "MENU (RIGHT-CLICK)", "メニュー（右クリック）" },
        ["settings.menuHint"] = new[] { "Выберите, какие пункты показывать в меню питомца.", "Choose which items appear in the pet menu.", "ペットのメニューに表示する項目を選択します。" },
        ["settings.behaviorGroup"] = new[] { "ПОВЕДЕНИЕ", "BEHAVIOR", "行動" },
        ["settings.defaultBehavior"] = new[] { "Поведение новых питомцев", "Behavior for new pets", "新しいペットの行動" },
        ["settings.behaviorHint"] = new[] { "Текущему питомцу поведение можно сменить в его меню по правому клику.", "Change the current pet's behavior from its right-click menu.", "現在のペットの行動は右クリックメニューで変更できます。" },
        ["settings.followOffset"] = new[] { "Отступ от курсора при следовании", "Cursor offset when following", "追従時のカーソルからのオフセット" },
        ["settings.stopTalk"] = new[] { "Останавливаться, пока говорит", "Pause while speaking", "話している間は停止" },
        ["settings.interval"] = new[] { "Интервал реплик", "Speech interval", "セリフの間隔" },
        ["settings.weatherChance"] = new[] { "Вероятность погодной фразы", "Weather phrase chance", "天気フレーズの確率" },
        ["settings.weatherCity"] = new[] { "Город для погоды", "City for weather", "天気の都市" },
        ["settings.weatherCityHint"] = new[] { "Оставьте пустым — ePet определит местоположение по IP. Погода берётся у Open-Meteo, ключ не нужен.", "Leave empty to detect location by IP. Weather comes from Open-Meteo; no key needed.", "空欄なら IP で位置を推定します。天気は Open-Meteo から取得し、キーは不要です。" },
        ["settings.customShare"] = new[] { "Доля своих фраз", "Custom phrase share", "オリジナルフレーズの割合" },
        ["settings.customHint"] = new[] { "По одной фразе на строку. Свои фразы используются как есть, без добавления погоды. 0% — только встроенные реплики, 100% — только ваши.", "One phrase per line. Used as-is, without a weather suffix. 0% = built-in only, 100% = yours only.", "1行に1つ。天気は付きません。0% = 内蔵のみ、100% = オリジナルのみ。" },
        ["settings.tasksGroup"] = new[] { "СВОИ ЗАДАЧИ (CMD)", "CUSTOM TASKS (CMD)", "カスタムタスク (CMD)" },
        ["settings.tasksHint"] = new[] { "Задачи появляются в подменю «Поболтать» у питомца. Команда выполняется через cmd.exe в папке настроек ePet. Можно указать команду или путь к .cmd/.bat.", "Tasks appear in the pet's “Chat” submenu. The command runs through cmd.exe in the ePet settings folder. Use a command line or a path to a .cmd/.bat script.", "タスクはペットの「おしゃべり」サブメニューに表示されます。コマンドは ePet の設定フォルダーで cmd.exe から実行されます。コマンドラインか .cmd/.bat のパスを指定してください。" },
        ["settings.taskName"] = new[] { "Название", "Name", "名前" },
        ["settings.taskCommand"] = new[] { "Команда или путь к .cmd / .bat", "Command or path to .cmd / .bat", "コマンドまたは .cmd / .bat のパス" },
        ["settings.taskAdd"] = new[] { "Добавить", "Add", "追加" },
        ["settings.taskUpdate"] = new[] { "Сохранить изменения", "Update", "変更を保存" },
        ["settings.taskRemove"] = new[] { "Удалить", "Remove", "削除" },
        ["settings.taskBrowse"] = new[] { "Обзор…", "Browse…", "参照…" },
        ["settings.taskEmpty"] = new[] { "Задач пока нет", "No tasks yet", "タスクはまだありません" },
        ["settings.talkEnabled"] = new[] { "Питомцы разговаривают", "Pets talk", "ペットが話す" },
        ["settings.weatherEnabled"] = new[] { "Учитывать погоду", "Use weather", "天気を反映" },
        ["settings.menuPet"] = new[] { "«Погладить»", "“Pet”", "「なでる」" },
        ["settings.menuTalk"] = new[] { "«Поболтать»", "“Chat”", "「おしゃべり」" },
        ["settings.menuBehavior"] = new[] { "Поведение", "Behavior", "行動" },
        ["settings.menuSize"] = new[] { "Размер", "Size", "サイズ" },
        ["settings.menuSpeed"] = new[] { "Скорость", "Speed", "速度" },
        ["settings.menuPosition"] = new[] { "Позиция", "Position", "位置" },
        ["settings.menuToggles"] = new[] { "Поверх всех / клики", "On top / clicks", "最前面 / クリック" },
        ["settings.menuPause"] = new[] { "Пауза / скрыть", "Pause / hide", "一時停止 / 非表示" },
        ["settings.menuManage"] = new[] { "Переименовать / удалить", "Rename / delete", "名前変更 / 削除" },
        ["settings.menuSettings"] = new[] { "Настройки / панель", "Settings / panel", "設定 / パネル" },
        ["settings.info"] = new[] { "Питомец говорит сам раз в N минут, реагирует на время суток и погоду. Если сети нет, останутся реплики про время и ваши фразы. Реплику можно вызвать вручную: правый клик по питомцу → «Поболтать».", "Pets speak every N minutes, reacting to time of day and weather. Offline, time-based lines and your own phrases remain. Trigger manually: right-click → “Chat”.", "ペットは N 分ごとに話し、時間帯と天気に反応します。オフラインでも時間帯のセリフとオリジナルフレーズは使えます。手動で話す: 右クリック → 「おしゃべり」。" },
        ["settings.reset"] = new[] { "Сбросить", "Reset", "リセット" },
        ["settings.cancel"] = new[] { "Отмена", "Cancel", "キャンセル" },
        ["settings.save"] = new[] { "Сохранить", "Save", "保存" },
        ["settings.language"] = new[] { "Язык", "Language", "言語" },
        // Language names are always shown in their own language, whatever the UI language is.
        ["lang.ru"] = new[] { "Russian (Русский)", "Russian (Русский)", "Russian (Русский)" },
        ["lang.en"] = new[] { "English", "English", "English" },
        ["lang.ja"] = new[] { "Japanese (日本語)", "Japanese (日本語)", "Japanese (日本語)" },
        ["behavior.roam"] = new[] { "Гулять", "Roam", "彷徨う" },
        ["behavior.follow"] = new[] { "Следовать", "Follow", "追従" },
        ["behavior.sit"] = new[] { "Стоять", "Sit", "座る" },
        ["kind.gif"] = new[] { "Гифка", "GIF", "GIF" },
        ["kind.image"] = new[] { "Картинка", "Image", "画像" },
        ["unit.pxs"] = new[] { "px/с", "px/s", "px/秒" },
        ["unit.min"] = new[] { "мин", "min", "分" },
        ["copy.suffix"] = new[] { " (копия)", " (copy)", " (コピー)" },
        ["menu.pet"] = new[] { "Погладить", "Pet", "なでる" },
        ["menu.talk"] = new[] { "Поболтать", "Chat", "おしゃべり" },
        ["menu.askWeather"] = new[] { "Спросить о погоде", "Ask about the weather", "天気を聞いてみる" },
        ["menu.addCalendarTask"] = new[] { "Поставить задачу в календарь", "Add a task to the calendar", "カレンダーに予定を登録" },
        ["menu.openCalendar"] = new[] { "Открыть календарь", "Open calendar", "カレンダーを開く" },
        ["menu.createAlarm"] = new[] { "Создать будильник", "Set an alarm", "アラームをかける" },
        ["menu.justChat"] = new[] { "Просто пообщаться", "Just chat", "ただおしゃべりする" },
        ["prompt.calendarTask"] = new[] { "Что добавить в календарь?", "What should I add to the calendar?", "カレンダーに何を入れますか？" },
        ["prompt.calendarWhen"] = new[] { "Когда? (ДД.ММ.ГГГГ ЧЧ:ММ)", "When? (DD.MM.YYYY HH:MM)", "いつ？ (DD.MM.YYYY HH:MM)" },
        ["prompt.alarmTime"] = new[] { "На какое время поставить будильник? (ЧЧ:ММ)", "What time should the alarm ring? (HH:MM)", "アラームは何時にしますか？ (HH:MM)" },
        ["alarm.default"] = new[] { "Будильник", "Alarm", "アラーム" },
        ["say.weatherAt"] = new[] { "Сейчас в {0}: {1}, {2}.", "Right now in {0}: {1}, {2}.", "いま {0} は {1}、{2} だよ。" },
        ["say.weatherNoCity"] = new[] { "На улице {0}, {1}.", "Outside: {0}, {1}.", "外は {0}、{1} だよ。" },
        ["say.weatherOff"] = new[] { "Погода сейчас недоступна — кажется, я не вижу сеть.", "I can't reach the weather right now — the network seems to be away.", "いま天気が取れないみたい。ネットがつながっていないのかも。" },
        ["say.badTime"] = new[] { "Не разобрала время. Напиши, например, 25.12.2026 18:30.", "I couldn't read that time. Try something like 25.12.2026 18:30.", "時刻が読み取れなかったよ。25.12.2026 18:30 みたいに書いてね。" },
        ["say.badTimeShort"] = new[] { "Не разобрала время. Напиши, например, 07:30.", "I couldn't read that time. Try something like 07:30.", "時刻が読み取れなかったよ。07:30 みたいに書いてね。" },
        ["say.calendarAdded"] = new[] { "Записала в календарь: «{0}» на {1}.", "Added to the calendar: “{0}” at {1}.", "カレンダーに入れたよ: 「{0}」 {1}。" },
        ["say.alarmSet"] = new[] { "Будильник на {0} заведён. Разбужу!", "Alarm set for {0}. I'll wake you!", "アラームを {0} にかけたよ。起こすね！" },
        ["say.alarmRinging"] = new[] { "ヽ(ﾟДﾟ)ﾉ Будильник! {0}", "ヽ(ﾟДﾟ)ﾉ Alarm! {0}", "ヽ(ﾟДﾟ)ﾉ アラームだよ！ {0}" },
        ["say.taskRunning"] = new[] { "Запускаю задачу «{0}»…", "Running task “{0}”…", "タスク「{0}」を実行するね…" },
        ["say.taskDone"] = new[] { "Задача «{0}» готова.", "Task “{0}” is done.", "タスク「{0}」が終わったよ。" },
        ["say.taskFailed"] = new[] { "Задача «{0}» завершилась с ошибкой (код {1}).", "Task “{0}” failed with exit code {1}.", "タスク「{0}」は失敗したよ（コード {1}）。" },
        ["calendar.title"] = new[] { "Календарь", "Calendar", "カレンダー" },
        ["calendar.today"] = new[] { "Сегодня", "Today", "今日" },
        ["calendar.add"] = new[] { "Добавить задачу", "Add task", "予定を追加" },
        ["calendar.events"] = new[] { "ЗАДАЧИ НА ДЕНЬ", "TASKS FOR THE DAY", "この日の予定" },
        ["calendar.empty"] = new[] { "На этот день ничего нет", "Nothing planned for this day", "この日の予定はありません" },
        ["calendar.prev"] = new[] { "Предыдущий месяц", "Previous month", "前の月" },
        ["calendar.next"] = new[] { "Следующий месяц", "Next month", "次の月" },
        ["calendar.deleteTip"] = new[] { "Удалить задачу", "Delete task", "予定を削除" },
        ["calendar.description"] = new[] { "Добавлено через ePet", "Added from ePet", "ePet から追加" },
        ["menu.follow"] = new[] { "Следовать за курсором", "Follow the cursor", "カーソルに追従" },
        ["menu.roam"] = new[] { "Гулять", "Roam", "彷徨う" },
        ["menu.sit"] = new[] { "Стоять на месте", "Sit still", "その場に留まる" },
        ["menu.size"] = new[] { "Размер", "Size", "サイズ" },
        ["menu.speed"] = new[] { "Скорость", "Speed", "速度" },
        ["speed.slow"] = new[] { "Медленно", "Slow", "ゆっくり" },
        ["speed.normal"] = new[] { "Обычно", "Normal", "通常" },
        ["speed.fast"] = new[] { "Быстро", "Fast", "速く" },
        ["speed.veryFast"] = new[] { "Очень быстро", "Very fast", "とても速く" },
        ["menu.center"] = new[] { "В центр экрана", "Center on screen", "画面中央へ" },
        ["menu.random"] = new[] { "В случайное место", "Move randomly", "ランダムな場所へ" },
        ["menu.clickThrough"] = new[] { "Пропускать клики", "Click-through", "クリック透過" },
        ["menu.panel"] = new[] { "Панель ePet…", "ePet panel…", "ePet パネル…" },
        ["notify.clickOn"] = new[] { "Клики теперь проходят сквозь питомцев. Вернуть управление: меню ePet в трее.", "Clicks now pass through pets. Restore them from the ePet tray menu.", "クリックがペットを通過するようになりました。トレイの ePet メニューで戻せます。" },
        ["notify.clickOff"] = new[] { "Клики по питомцам снова работают.", "Clicks on pets work again.", "ペットへのクリックが再び有効になりました。" },
        ["notify.hidden"] = new[] { "Питомец скрыт. Вернуть всех: «Показать питомцев» на панели или в трее.", "Pet hidden. Show them all from the panel or tray.", "ペットを隠しました。パネルまたはトレイの「ペットを表示」で戻せます。" },
        ["tray.text"] = new[] { "ePet — питомцы на рабочем столе", "ePet — desktop pets", "ePet — デスクトップペット" },
        ["tray.panel"] = new[] { "Показать панель ePet", "Show ePet panel", "ePet パネルを表示" },
        ["tray.exit"] = new[] { "Выход", "Exit", "終了" },
        ["tray.balloon"] = new[] { "Питомцы уже гуляют по рабочему столу. Нажмите здесь, чтобы открыть панель.", "Pets are already walking on your desktop. Click here to open the panel.", "ペットはすでに散歩中です。ここをクリックしてパネルを開きます。" },
        ["tray.resumeWalk"] = new[] { "Продолжить прогулку", "Resume walking", "散歩を再開" },
        ["tray.clickOn"] = new[] { "Пропуск кликов: вкл", "Click-through: on", "クリック透過: オン" },
        ["tray.clickOff"] = new[] { "Пропуск кликов: выкл", "Click-through: off", "クリック透過: オフ" },
        ["dialog.save"] = new[] { "Сохранить", "Save", "保存" },
        ["dialog.cancel"] = new[] { "Отмена", "Cancel", "キャンセル" },
        ["weather.notFound"] = new[] { "Город не найден", "City not found", "都市が見つかりません" },
        ["weather.noLocation"] = new[] { "Не удалось определить местоположение", "Could not determine location", "位置を特定できませんでした" },
        ["weather.clear"] = new[] { "Ясно", "Clear", "晴れ" },
        ["weather.mostlyClear"] = new[] { "Малооблачно", "Mostly clear", "晴れ時々曇り" },
        ["weather.partlyCloudy"] = new[] { "Переменная облачность", "Partly cloudy", "曇り時々晴れ" },
        ["weather.overcast"] = new[] { "Пасмурно", "Overcast", "曇り" },
        ["weather.fog"] = new[] { "Туман", "Fog", "霧" },
        ["weather.drizzle"] = new[] { "Морось", "Drizzle", "霧雨" },
        ["weather.freezingDrizzle"] = new[] { "Ледяная морось", "Freezing drizzle", "着氷性の霧雨" },
        ["weather.rain"] = new[] { "Дождь", "Rain", "雨" },
        ["weather.freezingRain"] = new[] { "Ледяной дождь", "Freezing rain", "着氷性の雨" },
        ["weather.snow"] = new[] { "Снег", "Snow", "雪" },
        ["weather.snowGrains"] = new[] { "Снежные зёрна", "Snow grains", "雪粒" },
        ["weather.shower"] = new[] { "Ливень", "Shower", "にわか雨" },
        ["weather.snowfall"] = new[] { "Снегопад", "Snowfall", "降雪" },
        ["weather.thunder"] = new[] { "Гроза", "Thunderstorm", "雷雨" },
        ["weather.hail"] = new[] { "Гроза с градом", "Thunderstorm with hail", "ひょうを伴う雷雨" },
        ["weather.cloudy"] = new[] { "Облачно", "Cloudy", "くもり" },
        ["base.name"] = new[] { "София", "Jane", "Yuki" },
        ["base.description"] = new[] { "Базовый питомец ePet", "The default ePet companion", "ePet の標準ペット" },
    };
}

/// <summary>Shortcut for code: Loc.T("key").</summary>
public static class Loc
{
    public static string T(string key, params object[] args) => Localization.T(key, args);
}

/// <summary>
/// Markup extension: Text="{loc:Loc common.addPet}".
/// Derives from Binding so WPF applies it as a real binding in compiled BAML.
/// </summary>
public sealed class LocExtension : Binding
{
    public LocExtension(string key)
    {
        Path = new PropertyPath("[" + key + "]");
        Source = Localization.Instance;
        Mode = BindingMode.OneWay;
    }
}
