using Godot;
using System;

public partial class SubMenu_SpecialMove : BoxContainer
{
    [Export] public Button button;
    [Export] public SpecialMoveData berserk_data;
    [Export] public ScaleActionMenu scaleActionMenu;

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        if (button == null)                                     // Защита: если кнопка не назначена
        {                                                       // Открываем блок if
            GD.PushError("SubMenu_SpecialMove: button не назначен."); // Явная ошибка в консоль
            return;                                             // Выходим — подписываться не на что
        }                                                       // Закрываем блок if
        button.Text = berserk_data.display_name;
        button.Pressed += OnBerserkPressed;                     // Подписываемся на сигнал Pressed — сработает при нажатии кнопки
    }                                                           // Закрываем тело метода _Ready

    private void OnBerserkPressed()                             // Обработчик нажатия кнопки «Берсерк»
    {                                                           // Открываем тело метода OnBerserkPressed
        if (berserk_data == null)                               // Защита: если Berserk.tres не назначен
        {                                                       // Открываем блок if
            GD.PushError("SubMenu_SpecialMove: berserk_data не назначен. Перетащите Berserk.tres в инспекторе."); // Явная ошибка
            return;                                             // Выходим
        }                                                       // Закрываем блок if

        scaleActionMenu.scaleAction.player_interface.battle_system.TryActivateSpecialMove(berserk_data);
    }
}
