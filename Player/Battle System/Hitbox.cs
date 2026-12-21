using Godot;                                                    // Подключаем пространство имён Godot — доступ к Area3D, SphereShape3D, Node3D, SignalName
using System.Collections.Generic;                              // Подключаем System.Collections.Generic — нужен для HashSet<Node3D>

public partial class Hitbox : Area3D                           // Объявляем класс Hitbox, наследующий Area3D; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Hitbox

    [Signal] public delegate void HitLandedEventHandler(Node3D enemy, float damage); // Сигнал: удар попал по врагу; аргументы — враг и итоговый урон; BattleSystem подписывается на него для начисления шкалы действий

    [Export] public CollisionShape3D shape_node;                // Экспортируемая ссылка на дочерний CollisionShape3D — в нём лежит SphereShape3D, радиус которого мы меняем на время атаки

    private AttackData _current_attack;                         // Текущая атака, для которой активен hitbox; null = hitbox неактивен
    private float _damage_multiplier = 1.0f;                    // Множитель урона от зарядки (1.0 = без зарядки, до charge_damage_scale = полная зарядка)
    private bool _active = false;                               // Флаг «hitbox активен»; true — _PhysicsProcess проверяет попадания
    private HashSet<Node3D> _hit_targets = new();               // Множество уже поражённых врагов — чтобы один удар не бил одного врага дважды

    public override void _Ready()                               // Переопределяем _Ready — вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        Monitoring = false;                                     // По умолчанию hitbox выключен — активируется только на время атаки
    }                                                           // Закрываем тело метода _Ready

    public void Enable(AttackData attack, float damage_multiplier = 1.0f) // Публичный метод: активировать hitbox для конкретной атаки; damage_multiplier — множитель от зарядки
    {                                                           // Открываем тело метода Enable
        if (attack == null) return;                             // Защита: если атака не передана — ничего не делаем

        _current_attack = attack;                               // Сохраняем ссылку на атаку — из неё берём damage и hit_range
        _damage_multiplier = damage_multiplier;                 // Сохраняем множитель урона
        _hit_targets.Clear();                                   // Очищаем список поражённых врагов — новый удар может снова бить тех же врагов
        _active = true;                                         // Включаем флаг активности — _PhysicsProcess начнёт проверять попадания
        Position = attack.hit_offset;                           // Позиционируем hitbox относительно игрока (hit_offset из AttackData); (0,0,0) = центр игрока

        // Обновляем радиус сферы под hit_range из AttackData
        if (shape_node?.Shape is SphereShape3D existing_sphere) // Если у CollisionShape3D есть Shape и это SphereShape3D
        {                                                       // Открываем блок if
            var sphere = (SphereShape3D)existing_sphere.Duplicate(); // Дублируем сферу — чтобы изменение радиуса не задело другие Hitbox'ы, использующие тот же ресурс
            sphere.Radius = attack.hit_range;                   // Устанавливаем радиус = hit_range из AttackData
            shape_node.Shape = sphere;                          // Применяем новую сферу к CollisionShape3D
        }                                                       // Закрываем блок if

        Monitoring = true;                                      // Включаем мониторинг Area3D — Godot начнёт отслеживать перекрытия
    }                                                           // Закрываем тело метода Enable

    public void Disable()                                       // Публичный метод: выключить hitbox (вызывается по окончании атаки)
    {                                                           // Открываем тело метода Disable
        _active = false;                                        // Выключаем флаг активности — _PhysicsProcess перестанет проверять попадания
        _current_attack = null;                                 // Сбрасываем ссылку на атаку
        _hit_targets.Clear();                                   // Очищаем список поражённых врагов
        Monitoring = false;                                     // Выключаем мониторинг Area3D
    }                                                           // Закрываем тело метода Disable

    public override void _PhysicsProcess(double delta)          // Переопределяем _PhysicsProcess — вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        if (!_active || _current_attack == null) return;        // Если hitbox неактивен ИЛИ атака не задана — выходим

        foreach (var body in GetOverlappingBodies())            // Проходим по всем телам, которые сейчас перекрываются с hitbox'ом
        {                                                       // Открываем тело цикла
            if (body is not Node3D node) continue;              // Если тело — не Node3D (например, StaticBody3D без визуала) — пропускаем
            if (!node.IsInGroup("Enemy")) continue;             // Если тело не в группе "Enemy" — пропускаем (не враг)
            if (_hit_targets.Contains(node)) continue;          // Если этот враг уже поражён этой атакой — пропускаем (один удар = один хит по врагу)

            _hit_targets.Add(node);                             // Помечаем врага как поражённого — повторно не ударим

            float final_damage = _current_attack.damage * _damage_multiplier; // Итоговый урон = базовый урон атаки * множитель зарядки
            node.Call("TakeDamage", final_damage);              // Вызываем у врага метод TakeDamage(float); Call() безопасен — если метода нет, Godot просто залогирует предупреждение
            EmitSignal(SignalName.HitLanded, node, final_damage); // Эмитим сигнал HitLanded — BattleSystem начислит шкалу действий
        }                                                       // Закрываем тело цикла
    }                                                           // Закрываем тело метода _PhysicsProcess

}                                                               // Закрываем тело класса Hitbox