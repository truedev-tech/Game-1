using Godot;                                                    // Подключаем пространство имён Godot — доступ к ProgressBar, Input и т.д.

public partial class StaminaBar : ProgressBar                  // Объявляем класс StaminaBar, наследующий ProgressBar (UI-полоса); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса StaminaBar
    private Player_Interface player_interface;                  // Ссылка на корневой узел интерфейса игрока; получаем по пути "../.." из _Ready

    public override void _Ready()                               // Переопределяем _Ready — вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        player_interface = GetNode<Player_Interface>("../.."); // Получаем узел по относительному пути: 2 уровня вверх от этого ProgressBar; приводим к Player_Interface
        Value = player_interface.max_stamina;                  // Устанавливаем начальное значение полосы = максимальной стамине; Value — свойство ProgressBar (double), max_stamina — float, неявное приведение
    }                                                           // Закрываем тело метода _Ready

    public override void _PhysicsProcess(double delta)          // Переопределяем _PhysicsProcess — вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        player_interface.stamina = (float)Value;                // Сохраняем текущее значение полосы обратно в player_interface.stamina (приведение double → float)

        if (Input.IsActionPressed("Sprint"))                    // Если зажата кнопка бега
            Value -= 4;                                         // Уменьшаем стамину на 4 за кадр (бег тратит выносливость)

        if (Value <= player_interface.max_stamina)              // Если значение не превышает максимум (защита от переполнения вверх)
        {                                                       // Открываем блок if
            if (!Input.IsActionPressed("Sprint") || (!Input.IsActionPressed("Crouch") && player_interface.player.direction != Vector3.Zero)) // Если НЕ бежим ИЛИ (НЕ приседаем И персонаж движется) — восстанавливаем стамину
                Value += 2;                                     // Восстанавливаем +2 за кадр
        }                                                       // Закрываем блок if

        if (Input.IsActionPressed("Crouch") && player_interface.player.direction != Vector3.Zero) // Если зажат присед/кувырок И персонаж движется
            Value -= 6;                                         // Уменьшаем стамину на 6 за кадр (кувырок тратит больше бега)
    }                                                           // Закрываем тело метода _PhysicsProcess
}                                                               // Закрываем тело класса StaminaBar
