using Godot;

[GlobalClass]
public partial class ConsumableData : Resource
{
    [Export] public string display_name = "Item";          // Название в меню
    [Export] public string description = "";               // Описание (для подсказки)
    [Export] public int max_count = 3;                     // Максимальное количество в инвентаре
    public int current_count;                              // Текущее количество (runtime)

    [Export] public float action_cost = 25.0f;             // Стоимость в шкале действий (25 = 1 сегмент из 4)
    [Export] public float heal_amount = 0.0f;              // Восстановление HP
    [Export] public float stamina_restore = 0.0f;          // Восстановление стамины (опционально)
    [Export] public string anim_name = "";                 // Анимация использования (необязательно)
}