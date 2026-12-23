using Godot;                                                    // Подключаем пространство имён Godot — доступ к CharacterBody3D, Area3D, Label3D, Color и т.д.

public partial class Enemy_knight : CharacterBody3D                 // Объявляем класс Enemy, наследующий CharacterBody3D (оставляем ради коллизии/группы; физика движения удалена); partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Enemy

    [Signal] public delegate void ParryWindowOpenedEventHandler(); // Сигнал: открылось окно парирования (аналог signal parry_window_opened из GDScript)

    [Export] public Area3D hit_box;                                     // Ссылка на HitBox (Area3D) — путь "$Barbarian/Rig/Skeleton3D/2H_Axe/HitBox"; анимации, управлявшие monitoring, удалены
    [Export] public Label3D label_3d;                                   // Ссылка на Label3D — путь "$Label3D"; используется для подсветки при наведении/захвате цели

    public override void _EnterTree()                           // Вызывается при входе узла в дерево (аналог части _init, безопасен для AddToGroup)
    {                                                           // Открываем тело метода _EnterTree
        AddToGroup("Enemy");                                    // Добавляем врага в группу "enemy" — по ней Hitbox и RayCast определяют врагов (в GDScript — "enemy")
    }                                                           // Закрываем тело метода _EnterTree

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        _selected(false);                                        // Изначально скрываем/сбрасываем подсветку (как в оригинале)
    }                                                           // Закрываем тело метода _Ready

    // _physics_process полностью удалён:
    // — гравитация и velocity (движение)
    // — animation_player.play / current_animation (анимации)
    // — переключение hit_box.monitoring по анимации "Use_Item"

    public void parry_window()                                  // Метод: открыть окно парирования (вызывается извне)
    {                                                           // Открываем тело метода parry_window
        EmitSignal(SignalName.ParryWindowOpened);               // Эмитим сигнал ParryWindowOpened (аналог parry_window_opened.emit())
    }                                                           // Закрываем тело метода parry_window

    public void got_parried()                                   // Метод: врага успешно спарировали
    {                                                           // Открываем тело метода got_parried
        // В оригинале здесь проигрывалась анимация "Use_Item".
        // Анимации удалены — оставляем пустой метод-заглушку, чтобы внешние вызовы не ломались.
    }                                                           // Закрываем тело метода got_parried

    public void _selected(bool boolean)                          // Метод: подсветка врага при наведении прицелом (аналог selected(boolean))
    {                                                           // Открываем тело метода selected
        label_3d.Modulate = Color.Color8(1,1,1,1);                        // Белый цвет — «враг под прицелом, но не залочен»
        label_3d.Visible = boolean;                             // Показываем/скрываем Label3D
    }                                                           // Закрываем тело метода selected

    public void _lock_on(bool boolean)                           // Метод: подсветка врага при захвате цели (аналог lock_on(boolean))
    {                                                           // Открываем тело метода lock_on
        label_3d.Modulate = Color.Color8(9,0,0,1);                          // Красный цвет — «враг залочен»
        label_3d.Visible = boolean;                             // Показываем/скрываем Label3D
    }                                                           // Закрываем тело метода lock_on

    public void TakeDamage(float amount)
    {
        GD.Print($"[Enemy] {Name} получил {amount} урона");
        // здесь уменьшение HP
    }

}                                                               // Закрываем тело класса Enemy
