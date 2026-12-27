using Godot;                                                    // Доступ к Control, Label, [Export], GD
using System.Collections.Generic;                              // Нужен для List<string> (история приёмов)

public partial class ChronologyOfBlows : Control               // ВАЖНО: наследуемся от Control, т.к. скрипт висит на узле "Combo List"
{                                                               // Открываем тело класса ChronologyOfBlows

    [Export] public Label move_list_label;                      // Ссылка на Label "Move List" (контекстные подсказки); назначается в инспекторе
    [Export] public Label complete_moves_label;                 // Ссылка на Label "Complete Moves" (выполненные приёмы); назначается в инспекторе
    [Export] public Player_Interface player_interface;          // Ссылка на корневой UI (если пусто — берётся GetParent() as Player_Interface)
    [Export] public int max_history = 8;                        // Сколько последних выполненных приёмов показывать в Complete Moves
    [Export] public bool clear_history_on_exit_battle = true;   // Очищать историю при выходе из Battle Mode
    [Export(PropertyHint.MultilineText)] public string outside_battle_hint = "Q — Battle Mode\nE — Scale Action Menu\nWASD — Move\nShift — Sprint\nC — Roll"; // Текст подсказок вне боя

    private Combo_List _comboList;                              // Ссылка на ресурс Combo_List (таблица переходов комбо)
    private readonly List<string> _completed_moves = new();     // История выполненных приёмов (последние max_history)
    private bool _last_weapon_drawn = false;                    // Предыдущее состояние weapon_drawn — для отслеживания входа/выхода из боя

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        if (player_interface == null)                           // Если ссылка не назначена в инспекторе
            player_interface = GetParent() as Player_Interface; // Берём родителя (Combo List лежит внутри Player Interface)
        if (player_interface == null)                           // Если всё ещё null
        {                                                       // Открываем блок if
            GD.PushError("ChronologyOfBlows: player_interface не найден. Назначьте Player_Interface в инспекторе."); // Ошибка в консоль
            return;                                             // Выходим — дальше работать не с чем
        }                                                       // Закрываем блок if

        var player = player_interface.player;                   // Достаём Player из Player_Interface
        if (player == null)                                     // Если player не назначен
        {                                                       // Открываем блок if
            GD.PushError("ChronologyOfBlows: player_interface.player не назначен."); // Ошибка в консоль
            return;                                             // Выходим
        }                                                       // Закрываем блок if

        if (player_interface.battle_system == null)                              // Если BattleSystem не назначен
        {                                                       // Открываем блок if
            GD.PushError("ChronologyOfBlows: player.battle_system не назначен."); // Ошибка в консоль
            return;                                             // Выходим
        }                                                       // Закрываем блок if

        _comboList = player_interface.battle_system.combo_list;                  // Достаём Combo_List из BattleSystem
        if (_comboList == null)                                 // Если Combo_List не назначен
            GD.PushError("ChronologyOfBlows: battle_system.combo_list не назначен."); // Ошибка в консоль (но скрипт продолжит работать с fallback)

        player_interface.battle_system.AttackChanged += OnAttackChanged;         // Подписываемся на сигнал смены текущей атаки
        _last_weapon_drawn = player.weapon_drawn;               // Запоминаем текущее состояние боевого режима

        RefreshMoveList(player.weapon_drawn, player_interface.battle_system.CurrentAttack); // Первичная отрисовка подсказок
        UpdateCompleteMovesLabel();                             // Первичная отрисовка выполненных приёмов
    }                                                           // Закрываем тело метода _Ready

    public override void _ExitTree()                            // Вызывается при удалении узла из дерева
    {                                                           // Открываем тело метода _ExitTree
        if (player_interface.battle_system != null)                              // Если ссылка на BattleSystem ещё жива
            player_interface.battle_system.AttackChanged -= OnAttackChanged;     // Отписываемся от сигнала (защита от висячих подписок)
    }                                                           // Закрываем тело метода _ExitTree

    public override void _Process(double delta)                 // Вызывается каждый кадр
    {                                                           // Открываем тело метода _Process
        if (player_interface.battle_system == null) return;                      // Если BattleSystem не найден — выходим
        var player = player_interface.battle_system.player;                      // Достаём игрока
        if (player == null) return;                             // Если игрока нет — выходим

        if (_last_weapon_drawn != player.weapon_drawn)          // Если состояние Battle Mode изменилось (вход/выход)
        {                                                       // Открываем блок if
            _last_weapon_drawn = player.weapon_drawn;           // Запоминаем новое состояние

            if (!player.weapon_drawn && clear_history_on_exit_battle) // Если вышли из боя и нужно чистить историю
            {                                                   // Открываем вложенный if
                _completed_moves.Clear();                       // Очищаем список выполненных приёмов
                UpdateCompleteMovesLabel();                     // Обновляем лейбл Complete Moves (пусто)
            }                                                   // Закрываем вложенный if

            RefreshMoveList(player.weapon_drawn, player_interface.battle_system.CurrentAttack); // Обновляем подсказки под новое состояние боя
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода _Process

    private void OnAttackChanged(Variant attackVariant)
    {
        AttackData attack = attackVariant.As<AttackData>();                                                         // Открываем тело метода OnAttackChanged
        if (player_interface.battle_system == null) return;                      // Защита
        var player = player_interface.battle_system.player;                      // Достаём игрока
        if (player == null) return;                             // Защита

        if (attack != null && player.weapon_drawn)              // Если началась атака И мы в боевом режиме — это «выполненный приём»
        {                                                       // Открываем блок if
            string name = GetDisplayName(attack);               // Берём отображаемое имя атаки (display_name / anim_name / "Attack")
            if (!string.IsNullOrEmpty(name))                    // Если имя не пустое
            {                                                   // Открываем вложенный if
                _completed_moves.Add(name);                     // Добавляем приём в историю
                while (_completed_moves.Count > max_history)    // Если история длиннее лимита
                    _completed_moves.RemoveAt(0);               // Удаляем самый старый элемент (с начала)
            }                                                   // Закрываем вложенный if

            UpdateCompleteMovesLabel();                         // Обновляем Label Complete Moves
        }                                                       // Закрываем блок if

        RefreshMoveList(player.weapon_drawn, attack);           // Обновляем контекстные подсказки под текущую атаку
    }                                                           // Закрываем тело метода OnAttackChanged

    private void RefreshMoveList(bool weaponDrawn, AttackData currentAttack) // Обновляет Label "Move List" (контекстные команды)
    {                                                           // Открываем тело метода RefreshMoveList
        if (move_list_label == null) return;                    // Если Label не назначен — выходим

        if (!weaponDrawn)                                       // Если мы НЕ в боевом режиме
        {                                                       // Открываем блок if
            move_list_label.Text = outside_battle_hint;         // Показываем базовые подсказки (движение, Sprint, Roll, Battle Mode и т.д.)
            return;                                             // Выходим
        }                                                       // Закрываем блок if

        if (_comboList == null)                                 // Если Combo_List не назначен
        {                                                       // Открываем блок if
            move_list_label.Text = "Attack 1 / Attack 2";       // Fallback-подсказка по кнопкам атаки
            return;                                             // Выходим
        }                                                       // Закрываем блок if

        var lines = new List<string>();                         // Список строк для вывода в Label

        if (currentAttack != null)                              // Если сейчас идёт атака — показываем доступные следующие шаги комбо
        {                                                       // Открываем блок if
            var transitions = _comboList.GetTransitionsFrom(currentAttack); // Все переходы из текущей атаки
            if (transitions != null)                            // Если список переходов получен
            {                                                   // Открываем вложенный if
                foreach (var entry in transitions)              // Проходим по всем переходам
                {                                               // Открываем тело цикла
                    var trans = ToTransition(entry);            // Приводим элемент (ComboTransition или Variant) к ComboTransition
                    if (trans == null || trans.to_attack == null) continue; // Если переход пустой — пропускаем
                    string input = FormatInputKey(trans.input_key); // Форматируем ключ ввода ("Attack 1+Forward" → "Attack 1 + Вперёд")
                    string result = GetDisplayName(trans.to_attack); // Имя следующей атаки
                    lines.Add($"{input} → {result}");           // Строка подсказки: "Attack 1 + Вперёд → Cross"
                }                                               // Закрываем тело цикла
            }                                                   // Закрываем вложенный if

            if (lines.Count == 0)                               // Если переходов нет (комбо закончилось)
                lines.Add("—");                                 // Показываем прочерк — продолжений нет
        }                                                       // Закрываем блок if
        else                                                    // Если сейчас не в атаке — показываем стартеры комбо
        {                                                       // Открываем блок else
            var starters = _comboList.GetStarters();            // Все стартеры (from_attack == null)
            if (starters != null)                               // Если список стартеров получен
            {                                                   // Открываем вложенный if
                foreach (var entry in starters)                 // Проходим по всем стартерам
                {                                               // Открываем тело цикла
                    var trans = ToTransition(entry);            // Приводим элемент к ComboTransition
                    if (trans == null || trans.to_attack == null) continue; // Если пустой — пропускаем
                    string input = FormatInputKey(trans.input_key); // Форматируем ключ ввода
                    string result = GetDisplayName(trans.to_attack); // Имя атаки-стартера
                    lines.Add($"{input} → {result}");           // Строка подсказки: "Attack 1 → Hook"
                }                                               // Закрываем тело цикла
            }                                                   // Закрываем вложенный if

            if (lines.Count == 0)                               // Если стартеров нет
                lines.Add("Attack 1 / Attack 2");               // Fallback-подсказка
        }                                                       // Закрываем блок else

        move_list_label.Text = string.Join("\n", lines);        // Склеиваем строки через перенос строки и выводим в Label
    }                                                           // Закрываем тело метода RefreshMoveList

    private void UpdateCompleteMovesLabel()                     // Обновляет Label "Complete Moves" (история выполненных приёмов)
    {                                                           // Открываем тело метода UpdateCompleteMovesLabel
        if (complete_moves_label == null) return;               // Если Label не назначен — выходим
        complete_moves_label.Text = _completed_moves.Count == 0 // Если история пуста
            ? "—"                                               // Показываем прочерк
            : string.Join("\n", _completed_moves);              // Иначе выводим список выполненных приёмов построчно
    }                                                           // Закрываем тело метода UpdateCompleteMovesLabel

    private string GetDisplayName(AttackData attack)            // Возвращает читаемое имя атаки для UI
    {                                                           // Открываем тело метода GetDisplayName
        if (attack == null) return "—";                         // Если атака null — прочерк
        if (!string.IsNullOrEmpty(attack.display_name))         // Если задано display_name в .tres
            return attack.display_name;                         // Возвращаем его
        if (!string.IsNullOrEmpty(attack.anim_name))            // Иначе если есть anim_name
            return attack.anim_name;                            // Возвращаем anim_name (не идеально, но лучше чем пусто)
        return "Attack";                                        // Fallback
    }                                                           // Закрываем тело метода GetDisplayName

    private string FormatInputKey(string key)                   // Преобразует ключ ввода в читаемую подсказку
    {                                                           // Открываем тело метода FormatInputKey
        if (string.IsNullOrEmpty(key)) return "?";              // Если ключ пустой — "?"
        return key.Replace("+Forward", " + Вперёд")             // Направление вперёд
                  .Replace("+Backward", " + Назад")             // Направление назад
                  .Replace("+Left", " + Влево")                 // Направление влево
                  .Replace("+Right", " + Вправо");              // Направление вправо
    }                                                           // Закрываем тело метода FormatInputKey

    private ComboTransition ToTransition(object entry)          // Безопасно приводит элемент массива (ComboTransition или Variant) к ComboTransition
    {                                                           // Открываем тело метода ToTransition
        if (entry is ComboTransition ct) return ct;             // Если элемент уже ComboTransition — возвращаем
        if (entry is Variant v)                                 // Если элемент — Variant (нетипизированный Godot.Collections.Array)
            return v.AsGodotObject() as ComboTransition;        // Разворачиваем Variant в GodotObject и приводим к ComboTransition
        return null;                                            // Иначе null
    }                                                           // Закрываем тело метода ToTransition

}                                                               // Закрываем тело класса ChronologyOfBlows
