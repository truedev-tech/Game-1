using Godot;                                                    // Подключаем пространство имён Godot — доступ к ProgressBar, SignalName и т.д.

public partial class ActionRealTimeBar : ProgressBar           // UI-полоса шкалы действий; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса ActionRealTimeBar

    private Player_Interface player_interface;                  // Ссылка на корневой UI-интерфейс (получаем по пути "../.."); через неё берём action_gauge

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        player_interface = GetNode<Player_Interface>("../..");  // Получаем Player_Interface по относительному пути: 2 уровня вверх (как в StaminaBar)

        if (player_interface == null)                           // Защита: если Player_Interface не найден
        {                                                       // Открываем блок if
            GD.PushError("ActionRealTimeBar: Player_Interface не найден по пути '../..'."); // Явная ошибка в консоль
            return;                                             // Выходим — дальше работать не с чем
        }                                                       // Закрываем блок if

        if (player_interface.action_gauge == null)              // Защита: если action_gauge не назначен в Player_Interface
        {                                                       // Открываем блок if
            GD.PushError("ActionRealTimeBar: action_gauge не назначен в Player_Interface. Перетащите ActionGauge в инспекторе Player_Interface."); // Явная ошибка в консоль
            return;                                             // Выходим
        }                                                       // Закрываем блок if

        player_interface.action_gauge.Changed += OnGaugeChanged; // Подписываемся на сигнал Changed — сработает при каждом изменении шкалы
        Value = player_interface.action_gauge.FillRatio * 100.0; // Устанавливаем начальное значение полосы (0..100) из FillRatio (0..1)
    }                                                           // Закрываем тело метода _Ready

    public override void _ExitTree()                            // Вызывается при удалении узла из дерева (закрытие сцены, смена уровня)
    {                                                           // Открываем тело метода _ExitTree
        if (player_interface != null && player_interface.action_gauge != null) // Если ссылки ещё живы
            player_interface.action_gauge.Changed -= OnGaugeChanged; // Отписываемся от сигнала — защита от висячих ссылок
    }                                                           // Закрываем тело метода _ExitTree

    private void OnGaugeChanged(float current, float max)       // Обработчик сигнала Changed: шкала изменилась
    {                                                           // Открываем тело метода OnGaugeChanged
        Value = (current / max) * 100.0;                        // Пересчитываем в проценты: (текущее / максимум) * 100 → устанавливаем Value
        GD.Print($"[ActionRealTimeBar] OnGaugeChanged: current={current}, max={max}, newValue={(current / max) * 100}");
    }                                                           // Закрываем тело метода OnGaugeChanged

}                                                               // Закрываем тело класса ActionRealTimeBar
