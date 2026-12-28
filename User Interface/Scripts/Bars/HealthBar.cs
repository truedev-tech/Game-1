using Godot;                                                    // Доступ к ProgressBar, Mathf

public partial class HealthBar : ProgressBar                  // UI-полоса здоровья; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса HealthBar

    private Player_Interface player_interface;                  // Ссылка на корневой UI-интерфейс (получаем по пути "../..")

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        player_interface = GetNode<Player_Interface>("../..");  // Получаем Player_Interface по относительному пути (как в StaminaBar)

        if (player_interface == null)                           // Защита: если Player_Interface не найден
        {                                                       // Открываем блок if
            GD.PushError("HealthBar: Player_Interface не найден по пути '../..'."); // Явная ошибка в консоль
            return;                                             // Выходим
        }                                                       // Закрываем блок if
        Value = player_interface.parameters_p.max_hp;                        // Текущее значение = полное HP (старт с полным здоровьем)
    }                                                           // Закрываем тело метода _Ready

    public void Spend(float amount)
    {
        Value = Mathf.Max(0.0, Value - amount);
        if (player_interface != null)
            player_interface.hp = (float)Value;             // Мгновенная синхронизация — TakeDamage сразу увидит новое HP
    }

    public override void _Process(double delta)                 // Вызывается каждый кадр (можно _PhysicsProcess — не критично, HP не тратится потоково)
    {                                                           // Открываем тело метода _Process
        if (player_interface != null)                           // Если ссылка на Player_Interface ещё жива
            player_interface.hp = (float)Value;                 // Синхронизируем Player_Interface.hp с текущим значением полосы
    }                                                           // Закрываем тело метода _Process

}                                                               // Закрываем тело класса HealthBar
