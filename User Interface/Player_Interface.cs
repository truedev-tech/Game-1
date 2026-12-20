using Godot;                                                    // Подключаем пространство имён Godot — доступ к Control, [Export] и т.д.

public partial class Player_Interface : Control                // Объявляем класс Player_Interface, наследующий Control (UI-элемент); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Player_Interface
    [Export] public float max_stamina = 1000.0f;                // Экспортируемая переменная: максимальный запас выносливости; значение по умолчанию 1000, редактируется в инспекторе
    public float stamina = 0.0f;                                // Публичное поле: текущая выносливость; НЕ [Export], т.к. это runtime-значение, которое меняется в игре; public — потому что к нему обращается StateMachine (player_interface.stamina)
    [Export] public Player player;                              // Экспортируемая ссылка на игрока (CharacterBody3D); назначается в инспекторе — нужна для связи UI с персонажем
}                                                               // Закрываем тело класса Player_Interface
