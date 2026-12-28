using Godot;                                                    // Подключаем пространство имён Godot — доступ к Resource, [GlobalClass], [Export]

[GlobalClass]                                                   // Регистрирует класс как глобальный тип в редакторе — позволяет вкладывать его в Combo_List и создавать .tres-файлы
public partial class ComboTransition : Resource                // Объявляем класс ComboTransition, наследующий Resource (сохраняемые данные); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса ComboTransition

    [Export] public AttackData from_attack;                     // Атака-источник перехода; null = стартер (переход из нейтрального состояния, без предыдущей атаки)
                                                                // В .tres оставьте поле пустым, если это стартер

    [Export] public string input_key = "";                      // Ключ ввода, который активирует переход: "Attack1", "Attack1+Forward", "QuickSlot1" и т.д.
                                                                // Формат: "<кнопка>" или "<кнопка>+<направление>"
                                                                // Примеры: "Attack1", "Attack2", "Attack1+Forward", "Attack1+Backward", "Attack2+Left", "QuickSlot1"..."QuickSlot4"
                                                                // BattleSystem.GetInputKey() собирает ключ именно в таком формате

    [Export] public AttackData to_attack;                       // Атака-цель перехода; null = «тупик» (ввод валиден, но ничего не делает — например, конец комбо)

}                                                               // Закрываем тело класса ComboTransition
