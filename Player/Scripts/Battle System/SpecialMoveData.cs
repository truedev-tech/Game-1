using Godot;                                                    // Доступ к Resource, [GlobalClass], [Export]

[GlobalClass]                                                   // Регистрирует класс как глобальный тип — можно создавать .tres-файлы
public partial class SpecialMoveData : Resource                // Описание одного специального умения (бафф/дебафф/лечение); partial обязателен
{                                                               // Открываем тело класса SpecialMoveData

    // ── Отображение в меню ─────────────────────────────────────
    [Export] public string display_name = "Special Move";       // Имя в меню (например, "Berserk")
    [Export] public string description = "";                    // Описание для подсказки (необязательно)
    [Export] public string anim_name = "";                      // Анимация при активации ("Player/..." или "Player Battle Mode (Fighter)/..."); пустое = без анимации

    // ── Стоимость и длительность ───────────────────────────────
    [Export] public float action_cost = 50.0f;                  // Сколько шкалы действий тратит (в процентах: 25 = 1 сегмент, 50 = 2, 100 = вся)
    [Export] public float duration = 10.0f;                     // Сколько секунд действует эффект; 0 = мгновенный (например, лечение)

    // ── Модификаторы (баффы/дебаффы) ────────────────────────────
    [Export] public float damage_multiplier = 1.0f;             // Множитель исходящего урона (1.5 = +50%, 2.0 = +100%)
    [Export] public float defense_multiplier = 1.0f;            // Множитель входящего урона/защиты (0.5 = получаешь вдвое меньше, 1.5 = получаешь больше — «стеклянная пушка»)
    [Export] public float speed_multiplier = 1.0f;              // Множитель скорости движения (1.0 = без изменений); пригодится для других умений

    // ── Мгновенные эффекты ─────────────────────────────────────
    [Export] public float heal_amount = 0.0f;                   // Разовое лечение при активации (0 = не лечит)

}                                                               // Закрываем тело класса SpecialMoveData