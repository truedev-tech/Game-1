using Godot;
using System.Collections.Generic;

public partial class Hitbox : Area3D
{
    [Signal] public delegate void HitLandedEventHandler(Node3D enemy, float damage);
    [Export] public CollisionShape3D shape_node;

    private AttackData _current_attack;
    private float _damage_multiplier = 1.0f;
    private bool _active = false;
    private HashSet<Node3D> _hit_targets = new();

    public override void _Ready()
    {
        Monitoring = false;
        Position = Vector3.Zero;                                // Гарантируем, что Hitbox в центре родителя
    }

    public void Enable(AttackData attack, float damage_multiplier = 1.0f)
    {
        if (attack == null) return;

        _current_attack = attack;
        _damage_multiplier = damage_multiplier;
        _hit_targets.Clear();
        _active = true;

        // Position здесь НЕ меняется — Hitbox остаётся в (0, 0, 0) относительно BattleSystem,
        // который в (0, 0, 0) относительно Player (CharacterBody3D).
        // Значит, Hitbox всегда в центре персонажа (как основной CollisionShape3D)
        // и наследует его трансформ при движении.

        if (shape_node?.Shape is SphereShape3D existing_sphere)
        {
            var sphere = (SphereShape3D)existing_sphere.Duplicate();
            sphere.Radius = attack.hit_range;
            shape_node.Shape = sphere;
        }

        Monitoring = true;
    }

    public void Disable()
    {
        _active = false;
        _current_attack = null;
        _hit_targets.Clear();
        Monitoring = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_active || _current_attack == null) return;

        foreach (var body in GetOverlappingBodies())
        {
            if (body is not Node3D node) continue;
            if (!node.IsInGroup("Enemy")) continue;
            if (_hit_targets.Contains(node)) continue;
            GD.Print($"[Hitbox] active={_active}, monitoring={Monitoring}, overlapping={GetOverlappingBodies().Count}");
            GD.Print($"[Hitbox] body={body.Name}, groupEnemy={(body is Node n && n.IsInGroup("Enemy"))}");
            _hit_targets.Add(node);
            float final_damage = _current_attack.damage * _damage_multiplier;
            node.Call("TakeDamage", final_damage);
            EmitSignal(SignalName.HitLanded, node, final_damage);
        }
    }
}