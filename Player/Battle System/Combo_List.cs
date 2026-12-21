using Godot;                                                    // Подключаем пространство имён Godot — доступ к Resource, [GlobalClass], [Export], Array<T>

[GlobalClass]                                                   // Регистрирует класс как глобальный тип в редакторе — можно создавать .tres-файлы этого ресурса
public partial class Combo_List : Resource                     // Объявляем класс Combo_List, наследующий Resource; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Combo_List

    [Export] public Godot.Collections.Array<ComboTransition> entries = new(); // Таблица переходов: каждая запись — (from_attack, input_key) → to_attack
                                                                              // from_attack == null → это стартер (переход из нейтрального состояния)

    public AttackData FindStarter(string input_key)             // Публичный метод: найти стартер по ключу ввода (из нейтрального состояния); возвращает null, если нет
    {                                                           // Открываем тело метода FindStarter
        foreach (var entry in entries)                          // Проходим по всем записям таблицы
        {                                                       // Открываем тело цикла
            if (entry.from_attack == null && entry.input_key == input_key) // Если это стартер (from_attack == null) И ключ ввода совпадает
                return entry.to_attack;                         // Возвращаем атаку-цель
        }                                                       // Закрываем тело цикла
        return null;                                            // Если ничего не нашли — возвращаем null
    }                                                           // Закрываем тело метода FindStarter

    public AttackData FindNext(AttackData current, string input_key) // Публичный метод: найти следующую атаку из текущей по ключу ввода; null, если перехода нет
    {                                                           // Открываем тело метода FindNext
        foreach (var entry in entries)                          // Проходим по всем записям таблицы
        {                                                       // Открываем тело цикла
            if (entry.from_attack != null && object.ReferenceEquals(entry.from_attack, current) && entry.input_key == input_key) // Если from_attack — тот же объект, что current, И ключ ввода совпадает
                return entry.to_attack;                         // Возвращаем атаку-цель (может быть null — «тупик», ввод валиден, но ничего не делает)
        }                                                       // Закрываем тело цикла
        return null;                                            // Если перехода нет — возвращаем null
    }                                                           // Закрываем тело метода FindNext

    public bool HasTransition(AttackData current, string input_key) // Публичный метод: есть ли вообще переход из current по input_key (независимо от to_attack)
    {                                                           // Открываем тело метода HasTransition
        foreach (var entry in entries)                          // Проходим по всем записям
        {                                                       // Открываем тело цикла
            if (entry.from_attack != null && object.ReferenceEquals(entry.from_attack, current) && entry.input_key == input_key) // Если from_attack == current И ключ ввода совпадает
                return true;                                    // Переход существует
        }                                                       // Закрываем тело цикла
        return false;                                           // Перехода нет
    }                                                           // Закрываем тело метода HasTransition

    public Godot.Collections.Array<ComboTransition> GetTransitionsFrom(AttackData current) // Публичный метод: все переходы из текущей атаки — для UI-подсказок (ComboHints)
    {                                                           // Открываем тело метода GetTransitionsFrom
        var result = new Godot.Collections.Array<ComboTransition>(); // Новый массив для результата
        foreach (var entry in entries)                          // Проходим по всем записям
        {                                                       // Открываем тело цикла
            if (entry.from_attack != null && object.ReferenceEquals(entry.from_attack, current)) // Если from_attack == current
                result.Add(entry);                              // Добавляем в результат
        }                                                       // Закрываем тело цикла
        return result;                                          // Возвращаем массив переходов
    }                                                           // Закрываем тело метода GetTransitionsFrom

    public Godot.Collections.Array<ComboTransition> GetStarters() // Публичный метод: все стартеры — для UI-подсказок из нейтрального состояния
    {                                                           // Открываем тело метода GetStarters
        var result = new Godot.Collections.Array<ComboTransition>(); // Новый массив для результата
        foreach (var entry in entries)                          // Проходим по всем записям
        {                                                       // Открываем тело цикла
            if (entry.from_attack == null)                      // Если это стартер
                result.Add(entry);                              // Добавляем в результат
        }                                                       // Закрываем тело цикла
        return result;                                          // Возвращаем массив стартеров
    }                                                           // Закрываем тело метода GetStarters

}                                                               // Закрываем тело класса Combo_List
