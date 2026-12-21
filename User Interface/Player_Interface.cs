using Godot;                                                    // Подключаем пространство имён Godot — доступ к Control, [Export] и т.д.

public partial class Player_Interface : Control                // Корневой UI-интерфейс игрока (хаб для UI-ссылок); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Player_Interface

    [Export] public float max_stamina = 1000.0f;                // Максимальный запас выносливости; редактируется в инспекторе
    public float stamina = 0.0f;                                // Текущая выносливость; runtime-значение (НЕ [Export]); public — читается StateMachine и StaminaBar

    [Export] public Player player;                              // Ссылка на игрока (CharacterBody3D); назначается в инспекторе
    [Export] public ActionGauge action_gauge;                   // НОВОЕ: ссылка на шкалу действий (ActionGauge); назначается в инспекторе
                                                                // Все UI-скрипты (ActionRealTimeBar, будущий ATBMenu) берут её отсюда через player_interface.action_gauge

}                                                               // Закрываем тело класса Player_Interface
