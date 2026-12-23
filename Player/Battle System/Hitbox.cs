using Godot;                                                    // Доступ к Area3D, SphereShape3D, Node3D, SignalName
using System.Collections.Generic;                              // Нужен для HashSet<Node3D>

public partial class Hitbox : Area3D                           // Hitbox атаки — Area3D; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Hitbox

    [Signal] public delegate void HitLandedEventHandler(Node3D enemy, float damage); // Сигнал: удар попал по врагу

    [Export] public CollisionShape3D shape_node;                // Ссылка на дочерний CollisionShape3D (SphereShape3D)
    [Export] public BattleSystem battle_system;                 // Ссылка на BattleSystem (родитель); если не назначена — берётся через GetParent()

    private AttackData _current_attack;                         // Текущая атака (runtime); null = hitbox неактивен
    private float _damage_multiplier = 1.0f;                    // Множитель урона от зарядки (1.0 = без зарядки)
    private bool _active = false;                               // Флаг «hitbox активен»
    private HashSet<Node3D> _hit_targets = new();               // Уже поражённые враги (один удар = один хит по врагу)

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        Monitoring = false;                                     // По умолчанию hitbox выключен
        if (battle_system == null)                              // Если ссылка не назначена в инспекторе
            battle_system = GetParent() as BattleSystem;        // Берём родителя (Hitbox — child of BattleSystem)
        if (battle_system == null)                              // Если всё ещё null
            GD.PushError("Hitbox: battle_system не найден. Hitbox должен быть child of BattleSystem (или назначьте в инспекторе).");
    }                                                           // Закрываем тело метода _Ready

    public void Enable(AttackData attack, float damage_multiplier = 1.0f) // Активировать hitbox для конкретной атаки
    {                                                           // Открываем тело метода Enable
        if (attack == null) return;                             // Защита

        _current_attack = attack;                               // Сохраняем ссылку на атаку
        _damage_multiplier = damage_multiplier;                 // Сохраняем множитель зарядки
        _hit_targets.Clear();                                   // Очищаем список поражённых врагов
        _active = true;                                         // Включаем флаг активности

        if (shape_node?.Shape is SphereShape3D existing_sphere) // Если у CollisionShape3D есть Shape и это SphereShape3D
        {                                                       // Открываем блок if
            var sphere = (SphereShape3D)existing_sphere.Duplicate(); // Дублируем сферу — чтобы не задеть другие Hitbox'ы
            sphere.Radius = attack.hit_range;                   // Устанавливаем радиус = hit_range из AttackData
            shape_node.Shape = sphere;                          // Применяем новую сферу
        }                                                       // Закрываем блок if

        Monitoring = true;                                      // Включаем мониторинг Area3D
    }                                                           // Закрываем тело метода Enable

    public void Disable()                                       // Выключить hitbox (по окончании атаки)
    {                                                           // Открываем тело метода Disable
        _active = false;                                        // Выключаем флаг активности
        _current_attack = null;                                 // Сбрасываем ссылку на атаку
        _hit_targets.Clear();                                   // Очищаем список поражённых врагов
        Monitoring = false;                                     // Выключаем мониторинг Area3D
    }                                                           // Закрываем тело метода Disable

    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        if (!_active || _current_attack == null) return;        // Если hitbox неактивен ИЛИ атака не задана — выходим

        foreach (var hit_body in GetOverlappingBodies())        // Проходим по всем телам, перекрывающимся с hitbox'ом
        {                                                       // Открываем тело цикла
            if (!hit_body.IsInGroup("Enemy")) continue;         // Если не в группе "Enemy" — пропускаем
            if (_hit_targets.Contains(hit_body)) continue;      // Если этот враг уже поражён — пропускаем

            _hit_targets.Add(hit_body);                         // Помечаем врага как поражённого

            float special_multiplier = battle_system?.DamageMultiplier ?? 1.0f; // Множитель от активного Special Move (1.0, если нет)
            float final_damage = _current_attack.damage * _damage_multiplier * special_multiplier; // Итоговый урон: базовый * зарядка * бафф

            hit_body.Call("TakeDamage", final_damage);          // Вызываем у врага TakeDamage(float)
            EmitSignal(SignalName.HitLanded, hit_body, final_damage); // Эмитим сигнал — BattleSystem начислит шкалу действий
        }                                                       // Закрываем тело цикла
    }                                                           // Закрываем тело метода _PhysicsProcess

}                                                               // Закрываем тело класса Hitbox