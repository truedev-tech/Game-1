using Godot;
using System.Collections.Generic;

public partial class SubMenu_SpecialMove : BoxContainer
{
    [Export] public ScaleActionMenu scaleActionMenu;
    [Export] public Godot.Collections.Array<SpecialMoveData> available_moves = new();

    private List<Button> _move_buttons = new();

    public override void _Ready()     
    {                                                          
        RebuildSMList();
    }                                                           

    public void RebuildSMList()
    {
        foreach (var btn in _move_buttons)
        {
            btn.QueueFree();
        }
        _move_buttons.Clear();

        foreach (var move in available_moves)
        {
            var btn = new Button();
            btn.Text = $"{move.display_name} ({move.action_cost}AP)";
            btn.TooltipText = move.description;
            btn.Disabled = move.action_cost <= 0;

            var captured_move = move;

            btn.Pressed += () => OnItemPressed(captured_move);

            AddChild(btn);
            _move_buttons.Add(btn);
        }

        foreach (var btn in _move_buttons)
        {
            if (!btn.Disabled)
            {
                btn.GrabFocus(); break;
            }
        }
    }

    private void OnItemPressed(SpecialMoveData move)
    {                                                           // Открываем тело метода OnItemPressed
        if (move == null || move.action_cost <= 0) return;    // Защита: если предмет null или закончился — выходим (ничего не делаем)

        var battle_system = scaleActionMenu?.scaleAction?.player_interface?.battle_system; // Достаём BattleSystem через цепочку ссылок:
                                                                                           // scaleActionMenu → scaleAction → player_interface → battle_system
                                                                                           // Оператор ?. — безопасная навигация (если любой элемент null — результат null, без исключения)
        if (battle_system == null)                              // Защита: если BattleSystem не найден
        {                                                       // Открываем блок if
            GD.PushError("SubMenu_SpecialMove: battle_system не найден."); // Явная ошибка в консоль — чтобы не молчать
            return;                                             // Выходим — использовать предмет некуда
        }                                                       // Закрываем блок if

        if (!battle_system.action_gauge.TrySpend(move.action_cost)) // Пытаемся списать стоимость предмета со шкалы действий (например, 25 = 1 сегмент)
        {                                                       // Открываем блок if (если не хватило)
            GD.Print($"[SpecialMove] Не хватает шкалы действий для {move.display_name} (нужно {move.action_cost})."); // Лог в консоль — для отладки
            return;                                             // Выходим — предмет не используется
        }                                                       // Закрываем блок if

        if (move.heal_amount > 0 && battle_system.player != null) // Если предмет лечит HP И игрок доступен
            battle_system.player.Heal(move.heal_amount);        // Вызываем у игрока метод Heal — восстановление HP через HealthBar

        GD.Print($"[SpecialMove] Использован {move.display_name}. Осталось: {move.action_cost}AP"); // Лог для отладки

        RebuildSMList();                                      // Перестраиваем список — обновляем текст кнопок (и disabled, если предмет закончился)
    }                                                           // Закрываем тело метода OnItemPressed

    public void Open()
    {
        Visible = true;
        if (_move_buttons != null)
            _move_buttons[0].GrabFocus(); // или первая кнопка в вашем списке
    }
}
