using Godot;                                                    // Подключаем пространство имён Godot — доступ к BoxContainer, Button, [Export], GD и т.д.
using System.Collections.Generic;                              // Подключаем System.Collections.Generic — нужен для List<Button>

public partial class SubMenu_Consum : BoxContainer             // Подменю расходуемых предметов (аналог ATB → Items из FF7R); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса SubMenu_Consum

    [Export] public ScaleActionMenu scaleActionMenu;            // Экспортируемая ссылка на родительское меню (ScaleActionMenu); назначается в инспекторе
                                                                // Через него получаем доступ к scaleAction → player_interface → battle_system

    [Export] public Godot.Collections.Array<ConsumableData> available_items = new(); // Экспортируемый массив предметов (ConsumableData .tres); назначается в инспекторе
                                                                                     // Это «конструктор» — можно добавлять любое количество предметов, меню само построит кнопки

    private List<Button> _item_buttons = new();                 // Приватный список созданных кнопок — чтобы потом удалять их при перестройке (QueueFree)
                                                                // Не [Export], т.к. это runtime-данные, создаются в _Ready/RebuildItemList

    public override void _Ready()                               // Переопределяем _Ready — вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        foreach (var item in available_items)                   // Проходим по всем предметам в массиве available_items
        {                                                       // Открываем тело цикла
            if (item.current_count == 0) item.current_count = item.max_count; // Если у предмета ещё не задано текущее количество (0) — выставляем полный запас (max_count)
                                                                              // Это защита от случая, когда current_count не инициализирован в .tres (runtime-поле, оно не сохраняется в файл)
        }                                                       // Закрываем тело цикла

        RebuildItemList();                                      // Строим кнопки для всех предметов сразу при старте
    }                                                           // Закрываем тело метода _Ready

    public void RebuildItemList()                               // Публичный метод: перестраивает список кнопок (вызывается при старте и после использования предмета)
    {                                                           // Открываем тело метода RebuildItemList
        foreach (var btn in _item_buttons)                      // Проходим по всем старым кнопкам, которые мы создали ранее
        {                                                       // Открываем тело цикла
            btn.QueueFree();                                    // Помечаем кнопку на удаление в конце кадра (безопасное удаление во время итерации)
        }                                                       // Закрываем тело цикла
        _item_buttons.Clear();                                  // Очищаем список — теперь он пустой, будем заполнять заново

        foreach (var item in available_items)                   // Проходим по всем предметам, чтобы создать для каждого кнопку
        {                                                       // Открываем тело цикла
            var btn = new Button();                             // Создаём новую кнопку (Button) програмно
            btn.Text = $"{item.display_name} (x{item.current_count})"; // Текст кнопки: «Potion (x3)» — имя предмета и его текущее количество
            btn.TooltipText = item.description;                 // Подсказка (всплывающая при наведении) — описание предмета из .tres
            btn.Disabled = item.current_count <= 0;             // Если предмет закончился (0 или меньше) — кнопка неактивна (нельзя нажать)

            var captured_item = item;                           // Захватываем ссылку на предмет в локальную переменную
                                                                // Критично: без этого лямбда захватит переменную цикла, и все кнопки будут ссылаться на последний предмет
            btn.Pressed += () => OnItemPressed(captured_item);  // Подписываемся на сигнал Pressed — при нажатии вызываем OnItemPressed с этим предметом

            AddChild(btn);                                      // Добавляем кнопку как дочерний узел этого BoxContainer (она появится в UI)
            _item_buttons.Add(btn);                             // Запоминаем кнопку в списке — чтобы потом удалить при следующей перестройке
        }                                                       // Закрываем тело цикла

        foreach (var btn in _item_buttons)                      // Проходим по всем только что созданным кнопкам
        {                                                       // Открываем тело цикла
            if (!btn.Disabled) { btn.GrabFocus(); break; }      // На первую доступную (не-disabled) кнопку ставим фокус и выходим из цикла
                                                                // Нужно для навигации с геймпада/клавиатуры — чтобы можно было сразу нажать A/Enter
        }                                                       // Закрываем тело цикла
    }                                                           // Закрываем тело метода RebuildItemList

    private void OnItemPressed(ConsumableData item)             // Приватный метод: обработчик нажатия на кнопку предмета
    {                                                           // Открываем тело метода OnItemPressed
        if (item == null || item.current_count <= 0) return;    // Защита: если предмет null или закончился — выходим (ничего не делаем)

        var battle_system = scaleActionMenu?.scaleAction?.player_interface?.battle_system; // Достаём BattleSystem через цепочку ссылок:
                                                                                           // scaleActionMenu → scaleAction → player_interface → battle_system
                                                                                           // Оператор ?. — безопасная навигация (если любой элемент null — результат null, без исключения)
        if (battle_system == null)                              // Защита: если BattleSystem не найден
        {                                                       // Открываем блок if
            GD.PushError("SubMenu_Consum: battle_system не найден."); // Явная ошибка в консоль — чтобы не молчать
            return;                                             // Выходим — использовать предмет некуда
        }                                                       // Закрываем блок if

        if (!battle_system.action_gauge.TrySpend(item.action_cost)) // Пытаемся списать стоимость предмета со шкалы действий (например, 25 = 1 сегмент)
        {                                                       // Открываем блок if (если не хватило)
            GD.Print($"[Consum] Не хватает шкалы действий для {item.display_name} (нужно {item.action_cost})."); // Лог в консоль — для отладки
            return;                                             // Выходим — предмет не используется
        }                                                       // Закрываем блок if

        if (item.heal_amount > 0 && battle_system.player != null) // Если предмет лечит HP И игрок доступен
            battle_system.player.Heal(item.heal_amount);        // Вызываем у игрока метод Heal — восстановление HP через HealthBar

        item.current_count--;                                   // Уменьшаем количество предмета на 1 (использовали)
        GD.Print($"[Consum] Использован {item.display_name}. Осталось: {item.current_count}"); // Лог для отладки

        RebuildItemList();                                      // Перестраиваем список — обновляем текст кнопок (и disabled, если предмет закончился)
    }                                                           // Закрываем тело метода OnItemPressed

    public void Open()
    {
        Visible = true;
        if (_item_buttons.Count > 0)
            _item_buttons[0].GrabFocus();
    }
}                                                               // Закрываем тело класса SubMenu_Consum