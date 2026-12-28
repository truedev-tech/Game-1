using Godot;                                                    // Подключаем пространство имён Godot — даёт доступ к Resource, ProjectSettings, атрибутам [GlobalClass] и [Export]

[GlobalClass]                                                   // Регистрирует класс как глобальный тип в редакторе Godot — позволяет создавать .tres-файлы этого ресурса через меню «New Resource» и выбирать его в инспекторе
public partial class Parameters_P : Resource                     // Объявляем класс Parameters_P, наследующий Resource (сохраняемый ресурс-данные); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса
    #region Physics_Parametrs
    [Export] public float speed;                                // Экспортируемая переменная: базовая скорость перемещения персонажа (используется в Movement, Crouch, Sprint и др.)
    [Export] public float spint_coeffidient;                    // Экспортируемая переменная: множитель скорости бега (Sprint); опечатка «spint_coeffidient» сохранена из оригинального GDScript, чтобы не ломать совместимость
    [Export] public float dodge_magnitude;                      // Экспортируемая переменная: величина/дистанция кувырка (dodge); в текущем коде напрямую не используется, но заложена под будущую механику
    [Export] public float max_stamina = 0.0f;
    [Export] public float max_hp = 0.0f;
    #endregion

    #region Animation
    [Export] public float custom_blend;                         // Экспортируемая переменная: коэффициент сглаживания (blend) при переключении анимаций; доступна для редактирования в .tres-файле
    #endregion

    public float gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle(); // Читаем настройку гравитации из Project Settings и приводим к float; не [Export], т.к. значение берётся из настроек проекта, а не задаётся вручную в .tres
}                                                               // Закрываем тело класса Parameters_P