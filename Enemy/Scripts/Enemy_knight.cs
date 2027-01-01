using Godot;
using System.Collections.Generic;

public partial class Enemy_knight : CharacterBody3D
{
    [Signal] public delegate void ParryWindowOpenedEventHandler();

    [Export] public CharacterStats stats;
    [Export] public Area3D hit_box;
    [Export] public Label3D label_3d;
    [Export] public AnimationPlayer anim_player;
    [Export] public CollisionShape3D detection_shape;          // Зона обнаружения (игрок + сопартийцы)
    [Export] public CollisionShape3D hitbox_shape_node;        // Дочерний CollisionShape3D у hit_box (сфера)

    [Export] public float patrol_radius = 8.0f;
    [Export] public float idle_time = 2.0f;
    [Export] public float walk_time = 3.0f;
    [Export] public float battle_distance = 3.0f;
    [Export] public float walk_speed_mult = 0.5f;
    [Export] public float damage_scale = 1.0f;
    [Export] public float hit_radius = 2.0f;

    private float MaxHP => stats?.MaxHP ?? 100.0f;
    private float WalkSpeed => (stats?.Speed ?? 5.0f) * walk_speed_mult;
    private float RunSpeed => stats?.Speed ?? 5.0f;
    private float BaseDamage => (stats?.PhysicalDamage ?? 10.0f) * damage_scale;
    private float PhysicalDefense => stats?.PhysicalDefense ?? 0.0f;

    public EnemyTier Tier => stats?.enemy_tier ?? EnemyTier.None;

    private enum State { Idle, Walk, Run, Battle, Return }
    private State _state = State.Idle;
    private float _state_timer = 0.0f;
    private Vector3 _home_position;
    private float _current_hp;
    private bool _is_attacking = false;
    private bool _hook_phase = true;

    // ── ЦЕЛЬ: теперь это может быть Player ИЛИ FriendAI ────────
    private Node3D _target;                                     // Текущая цель (Player или FriendAI); null = цели нет
    private readonly HashSet<Node3D> _hit_targets = new();      // Уже поражённые цели за одну атаку

    public override void _EnterTree() => AddToGroup("Enemy");

    public override void _Ready()
    {
        if (stats != null)
        {
            stats.Recalculate();

            switch (stats.enemy_tier)
            {
                case EnemyTier.Base:
                    idle_time = 2.0f; walk_time = 3.0f; battle_distance = 3.0f;
                    break;
                case EnemyTier.Elite:
                    idle_time = 1.5f; walk_time = 2.5f; battle_distance = 3.5f;
                    break;
                case EnemyTier.Boss:
                    idle_time = 1.0f; walk_time = 2.0f; battle_distance = 4.0f;
                    break;
            }
        }
        else
            GD.PushError("Enemy_knight: stats не назначен.");

        _current_hp = MaxHP;
        _home_position = GlobalPosition;
        _selected(false);

        if (anim_player != null)
            anim_player.AnimationFinished += OnAnimationFinished;

        ConfigureHitbox();
    }

    public override void _ExitTree()
    {
        if (anim_player != null && IsInstanceValid(anim_player))
            anim_player.AnimationFinished -= OnAnimationFinished;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsOnFloor())
            Velocity += new Vector3(0, -9.8f * (float)delta, 0);

        switch (_state)
        {
            case State.Idle: TickIdle(delta); break;
            case State.Walk: TickWalk(delta); break;
            case State.Run: TickRun(delta); break;
            case State.Battle: TickBattle(delta); break;
            case State.Return: TickReturn(delta); break;
        }

        // Урон: один раз за удар, по любой цели (Player или FriendAI) в hitbox
        if (_state == State.Battle && hit_box != null && hit_box.Monitoring)
        {
            foreach (var body in hit_box.GetOverlappingBodies())
            {
                if (body is not Node3D target) continue;                        // Только Node3D
                if (!IsValidTarget(target)) continue;                           // Только валидная цель (Player/Friend)
                if (!IsTargetAlive(target)) continue;                           // Только живая
                if (_hit_targets.Contains(target)) continue;                    // Уже били в этой атаке

                _hit_targets.Add(target);                                       // Помечаем
                float damage = BaseDamage * GetDamageMultiplier();              // Урон (защиту цель применит сама в TakeDamage)
                if (target.HasMethod("TakeDamage"))
                {
                    target.Call("TakeDamage", damage);
                    GD.Print($"[Enemy_knight] {Name} ударил {target.Name} на {damage:F1}");
                }
            }
        }

        MoveAndSlide();
    }

    // ── Поиск цели ─────────────────────────────────────────────

    private bool IsValidTarget(Node3D target)                   // Это вообще цель? (Player или Friend)
    {
        return target.IsInGroup("Player") || target.IsInGroup("Friend");
    }

    private bool IsTargetAlive(Node3D target)                   // Жива ли цель
    {
        if (target is Player p) return p.IsAlive;                // Player.IsAlive
        if (target is FriendAI f) return !f.IsDead;              // FriendAI.IsDead
        return true;                                             // Прочие — по умолчанию живы
    }

    private bool ShouldIgnoreForStealth(Node3D target)          // Скрытная цель? (только Player в приседе)
    {
        if (target is Player p) return p.pose == Player.is_crouch; // Player в приседе — невидим
        return false;                                            // FriendAI и прочие не имеют скрытности
    }

    private Node3D FindNearestTarget(float max_dist)            // Поиск ближайшей живой не-скрытной цели в радиусе max_dist
    {
        Node3D nearest = null;
        float best = max_dist;

        // Игрок
        foreach (var node in GetTree().GetNodesInGroup("Player"))
        {
            if (node is not Node3D t) continue;
            if (!IsTargetAlive(t)) continue;
            if (ShouldIgnoreForStealth(t)) continue;
            float d = GlobalPosition.DistanceTo(t.GlobalPosition);
            if (d < best) { best = d; nearest = t; }
        }

        // Сопартийцы
        foreach (var node in GetTree().GetNodesInGroup("Friend"))
        {
            if (node is not Node3D t) continue;
            if (!IsTargetAlive(t)) continue;
            float d = GlobalPosition.DistanceTo(t.GlobalPosition);
            if (d < best) { best = d; nearest = t; }
        }

        return nearest;
    }

    private bool IsTargetInDetectionZone()                      // Есть ли валидная цель в зоне обнаружения
    {
        if (detection_shape == null || detection_shape.Shape == null) return false;

        var space = GetWorld3D().DirectSpaceState;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = detection_shape.Shape,
            Transform = detection_shape.GlobalTransform,
            CollideWithBodies = true,
            CollisionMask = 1 | 4                              // Игрок (1) + сопартийцы (4)
        };

        var results = space.IntersectShape(query);
        foreach (var hit in results)
        {
            var collider_obj = hit["collider"].AsGodotObject();
            if (collider_obj is Node3D t
                && IsValidTarget(t)
                && IsTargetAlive(t)
                && !ShouldIgnoreForStealth(t))
                return true;
        }
        return false;
    }

    // ── Состояния FSM ──────────────────────────────────────────

    private void TickIdle(double delta)
    {
        anim_player?.Play("Enemy/Idle");
        Velocity = new Vector3(0, Velocity.Y, 0);
        _state_timer += (float)delta;
        if (_state_timer >= idle_time)
            ChangeState(State.Walk);
    }

    private void TickWalk(double delta)
    {
        anim_player?.Play("Enemy/Walk");
        _state_timer += (float)delta;

        if (IsTargetInDetectionZone())                           // Кто-то из партии в зоне видимости
        {
            _target = FindNearestTarget(patrol_radius);          // Запоминаем ближайшую цель
            ChangeState(State.Run);
            return;
        }

        float angle = Time.GetTicksMsec() / 1000.0f * 0.5f;
        Vector3 patrol_target = _home_position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * patrol_radius * 0.5f;
        Vector3 dir = patrol_target - GlobalPosition;
        dir.Y = 0;
        if (dir.Length() > 0.2f)
        {
            Velocity = dir.Normalized() * WalkSpeed * GetSpeedMultiplier();
            LookAt(GlobalPosition + dir.Normalized(), Vector3.Up);
        }

        if (_state_timer >= walk_time)
            ChangeState(State.Idle);
    }

    private void TickRun(double delta)
    {
        anim_player?.Play("Enemy/Run");

        // Если цель пропала — пробуем найти новую
        if (_target == null || !IsInstanceValid(_target) || !IsTargetAlive(_target))
            _target = FindNearestTarget(patrol_radius);

        if (_target == null)                                     // Никого нет
        {
            ChangeState(State.Return);
            return;
        }

        Vector3 dir = _target.GlobalPosition - GlobalPosition;
        dir.Y = 0;

        if (GlobalPosition.DistanceTo(_home_position) > patrol_radius) // Цель заманила за пределы патруля
        {
            _target = null;
            ChangeState(State.Return);
            return;
        }

        if (dir.Length() < battle_distance)                      // Догнали
        {
            ChangeState(State.Battle);
            return;
        }

        Velocity = dir.Normalized() * RunSpeed * GetSpeedMultiplier();
        LookAt(GlobalPosition + dir.Normalized(), Vector3.Up);
    }

    private void TickBattle(double delta)
    {
        Velocity = new Vector3(0, Velocity.Y, 0);

        if (_target == null || !IsInstanceValid(_target) || !IsTargetAlive(_target))
            _target = FindNearestTarget(patrol_radius);

        if (_target == null)
        {
            ChangeState(State.Return);
            return;
        }

        if (GlobalPosition.DistanceTo(_target.GlobalPosition) > battle_distance)
        {
            ChangeState(State.Run);
            return;
        }

        if (!_is_attacking)
        {
            _is_attacking = true;
            _hook_phase = true;
            _hit_targets.Clear();
            PlayAttackAnimation();
        }
    }

    private void TickReturn(double delta)
    {
        anim_player?.Play("Enemy/Walk");
        Vector3 dir = _home_position - GlobalPosition;
        dir.Y = 0;
        if (dir.Length() < 1.0f)
        {
            ChangeState(State.Idle);
            return;
        }
        Velocity = dir.Normalized() * WalkSpeed * GetSpeedMultiplier();
        LookAt(GlobalPosition + dir.Normalized(), Vector3.Up);
    }

    private void ChangeState(State new_state)
    {
        _state = new_state;
        _state_timer = 0.0f;
        if (new_state != State.Battle)
        {
            _is_attacking = false;
            _hit_targets.Clear();
            if (hit_box != null) hit_box.Monitoring = false;
        }
        if (new_state == State.Return)
            _target = null;                                      // Возврат — сбрасываем цель
    }

    // ── Атака ──────────────────────────────────────────────────

    private void PlayAttackAnimation()
    {
        anim_player?.Play("Enemy/Battle");
        anim_player?.Play("Enemy/Hook");
        if (hit_box != null) hit_box.Monitoring = true;
    }

    private void OnAnimationFinished(StringName anim_name)
    {
        if (!_is_attacking) return;

        if (anim_name == "Enemy/Hook")
        {
            _hook_phase = false;
            _hit_targets.Clear();
            anim_player?.Play("Enemy/Cross");
        }
        else if (anim_name == "Enemy/Cross")
        {
            _hook_phase = true;
            _hit_targets.Clear();
            anim_player?.Play("Enemy/Hook");
        }
    }

    // ── Урон / HP ──────────────────────────────────────────────

    public void TakeDamage(float amount)
    {
        float reduction = 100f / (100f + PhysicalDefense);
        float final = amount * reduction;

        _current_hp = Mathf.Max(0.0f, _current_hp - final);
        GD.Print($"[Enemy_knight] {Name} (tier {Tier}) получил {final:F1} (вход {amount:F1}), HP: {_current_hp:F1}/{MaxHP:F1}");

        if (_current_hp <= 0.0f)
        {
            GD.Print($"[Enemy_knight] {Name} погиб.");
            QueueFree();
        }
    }

    public float GetSpeedMultiplier() => Mathf.Lerp(0.5f, 1.0f, _current_hp / MaxHP);
    public float GetDamageMultiplier() => Mathf.Lerp(0.6f, 1.0f, _current_hp / MaxHP);

    // ── Прочее ─────────────────────────────────────────────────

    private void ConfigureHitbox()
    {
        if (hit_box != null)
        {
            hit_box.Monitoring = false;
            hit_box.CollisionLayer = 2;                          // Слой Enemy
            hit_box.CollisionMask = 1 | 4;                       // Игрок (1) + сопартийцы (4)
        }

        if (hitbox_shape_node?.Shape is SphereShape3D sphere)
        {
            var dup = (SphereShape3D)sphere.Duplicate();
            dup.Radius = hit_radius;
            hitbox_shape_node.Shape = dup;
        }
    }
    public void _selected(bool boolean)
    {
        label_3d.Modulate = Color.Color8(1, 1, 1, 1);
        label_3d.Visible = boolean;
    }

    public void _lock_on(bool boolean)
    {
        label_3d.Modulate = Color.Color8(9, 0, 0, 1);
        label_3d.Visible = boolean;
    }
}