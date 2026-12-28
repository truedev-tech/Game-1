using Godot;                                                    // Доступ к Node, Mathf, SignalName

public partial class ActionGauge : Node                       // Шкала действий (аналог ATB); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса ActionGauge

    [Export] public float max_value = 100.0f;                   // Максимальное значение шкалы (100% = полная); всё в процентах
    [Export] public int segment_count = 4;                      // Количество сегментов для визуализации (4 сегмента по 25%)

    private float _current = 0.0f;                              // Текущее значение шкалы (0..max_value); private — меняется только через методы

    public float Current => _current;                           // Публичное свойство только для чтения — текущее значение
    public float Max => max_value;                              // Публичное свойство только для чтения — максимум
    public float SegmentSize => max_value / segment_count;      // Размер одного сегмента (100 / 4 = 25)
    public int CurrentSegments => Mathf.FloorToInt(_current / SegmentSize); // Сколько целых сегментов заполнено (0..4)
    public float FillRatio => _current / max_value;             // Доля заполнения (0..1) — для ProgressBar.Value

    [Signal] public delegate void ChangedEventHandler(float current, float max); // Сигнал: шкала изменилась; UI подписывается на него

    public void Add(float amount)                               // Добавить к шкале amount (в процентах); используется при попадании обычной атакой
    {                                                           // Открываем тело метода Add
        float old = _current;                                   // Запоминаем старое значение, чтобы не эмитить сигнал, если ничего не изменилось
        _current = Mathf.Min(_current + amount, max_value);    // Прибавляем, но не превышаем максимум (Min — защита от переполнения)
        if (!Mathf.IsEqualApprox(old, _current))               // Если значение реально изменилось (сравнение float с эпсилоном)
            EmitSignal(SignalName.Changed, _current, max_value); // Эмитим сигнал Changed — UI обновит полосу
        GD.Print($"[ActionGauge] Add({amount}) — current={_current} → {_current + amount}");
    }                                                           // Закрываем тело метода Add

    public bool TrySpend(float amount)                         // Попытаться списать amount (в процентах); возвращает true, если хватило
    {                                                           // Открываем тело метода TrySpend
        if (_current < amount) return false;                   // Если на шкале меньше, чем нужно — ничего не списываем, возвращаем false
        _current -= amount;                                    // Списываем стоимость
        EmitSignal(SignalName.Changed, _current, max_value);   // Эмитим сигнал Changed — UI обновит полосу
        return true;                                           // Успех — вызывающий код может запускать ATB-атаку
    }                                                           // Закрываем тело метода TrySpend

    public void Reset()                                        // Сбросить шкалу в 0 (например, при смерти или начале боя)
    {                                                           // Открываем тело метода Reset
        _current = 0.0f;                                       // Обнуляем значение
        EmitSignal(SignalName.Changed, _current, max_value);   // Эмитим сигнал Changed — UI обновит полосу
    }                                                           // Закрываем тело метода Reset

}                                                               // Закрываем тело класса ActionGauge
