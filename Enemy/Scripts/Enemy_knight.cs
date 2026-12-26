using Godot;
using System.Collections.Generic;

public partial class Enemy_knight : CharacterBody3D
{
    #region Signals
    [Signal] public delegate void ParryWindowOpenedEventHandler();
    #endregion

    #region Export
    [Export] public Area3D hit_box;
    [Export] public Label3D label_3d;
    [Export] public AnimationPlayer anim_player;
    [Export] public CollisionShape3D detection_shape; // зона обнаружения
    [Export] public Player _player;
    #endregion

    #region Private
    private enum State { Idle, Walk, Run, Battle, Return }
    private State _state = State.Idle;
    private Vector3 _home_position;
    private bool _is_attacking = false;
    private bool _hook_phase = true;
    private bool _has_hit_player_this_attack = false;
    #endregion

    #region float
    [Export]public float base_damage = 0.0f;
    [Export] public float patrol_radius = 8.0f;       // радиус зоны патрулирования
    [Export] public float idle_time = 2.0f;
    [Export] public float walk_time = 3.0f;
    [Export] public float walk_speed = 1.5f;
    [Export] public float run_speed = 4.0f;
    [Export] public float max_hp = 100.0f;
    private float _state_timer = 0.0f;
    private float _current_hp;
    #endregion

    public override void _EnterTree() => AddToGroup("Enemy");

    public override void _Ready()
    {
        _home_position = GlobalPosition;
        _current_hp = max_hp;
        _selected(false);
        // Подписка на AnimationFinished — ОДИН РАЗ за всю жизнь врага
        if (anim_player != null)
        { anim_player.AnimationFinished += OnAnimationFinished; }

        // Поиск игрока
        foreach (var node in GetTree().GetNodesInGroup("Player"))
        {
            if (node is Player p) { _player = p; break; }
        }
        if (_player == null)
            GD.PushError("Enemy_knight: Player не найден в группе 'Player'.");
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

        // Урон игроку — только в Battle, только если hit_box активен и ещё не били
        if (_state == State.Battle && hit_box != null && hit_box.Monitoring && !_has_hit_player_this_attack)
        {
            foreach (var body in hit_box.GetOverlappingBodies())
            {
                if (body is Player player && player.IsAlive)
                {
                    float damage = base_damage * GetDamageMultiplier();   // базовый урон * множитель от HP врага
                    _player.TakeDamage(damage);
                    _has_hit_player_this_attack = true;              // Один удар = один хит по игроку
                    break;
                }
            }
        }

        MoveAndSlide();
    }

    private void TickIdle(double delta)
    {
        anim_player.Play("Enemy/Idle", 0.2);
        _state_timer += (float)delta;
        if (_state_timer >= idle_time)
            ChangeState(State.Walk);
    }

    private void TickWalk(double delta)
    {
        anim_player.Play("Enemy/Walk", 0.2);
        _state_timer += (float)delta;

        // Проверка игрока в зоне обнаружения
        if (IsPlayerInDetectionZone() && _player != null && _player.pose != Player.is_crouch)
        {
            ChangeState(State.Run);
            return;
        }

        // Простое патрулирование: ходим вокруг дома
        float angle = Time.GetTicksMsec() / 1000.0f * 0.5f;
        Vector3 target = _home_position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * patrol_radius * 0.5f;
        Vector3 dir = (target - GlobalPosition);
        dir.Y = 0;
        if (dir.Length() > 0.2f)
        {
            Velocity = dir.Normalized() * walk_speed;
            LookAt(GlobalPosition + dir.Normalized(), Vector3.Up);
        }

        if (_state_timer >= walk_time)
        {
            ChangeState(State.Idle);
            Velocity = Vector3.Zero;
        }
    }

    private void TickRun(double delta)
    {
        anim_player.Play("Enemy/Run");
        if (_player == null) { ChangeState(State.Return); return; }

        Vector3 dir = _player.GlobalPosition - GlobalPosition;
        dir.Y = 0;

        // Если игрок вне зоны патрулирования — теряем интерес
        if (GlobalPosition.DistanceTo(_home_position) > patrol_radius)
        {
            ChangeState(State.Return);
            return;
        }

        if (dir.Length() < 1.5f) // добежали
        {
            ChangeState(State.Battle);
            return;
        }

        Velocity = dir.Normalized() * run_speed;
        LookAt(GlobalPosition + dir.Normalized(), Vector3.Up);
    }

    private void TickBattle(double delta)
    {
        Velocity = Vector3.Zero;

        if (_player == null) { ChangeState(State.Return); return; }

        // Если игрок вышел из малой зоны — догоняем
        if (GlobalPosition.DistanceTo(_player.GlobalPosition) > 3.0f)
        {
            ChangeState(State.Run);
            return;
        }

        if (!_is_attacking)
        {
            _is_attacking = true;
            _hook_phase = true;
            PlayAttackAnimation();
        }
    }

    private void TickReturn(double delta)
    {
        anim_player.Play("Enemy/Walk");
        Vector3 dir = _home_position - GlobalPosition;
        dir.Y = 0;
        if (dir.Length() < 1.0f)
        {
            ChangeState(State.Idle);
            return;
        }
        Velocity = dir.Normalized() * walk_speed;
        LookAt(GlobalPosition + dir.Normalized(), Vector3.Up);
    }

    private void ChangeState(State newState)
    {
        _state = newState;
        _state_timer = 0.0f;
        if (newState != State.Battle)
        {
            _is_attacking = false;
            if (hit_box != null) hit_box.Monitoring = false;
        }
    }

    private bool IsPlayerInDetectionZone()
    {
        if (detection_shape == null || detection_shape.Shape == null) return false;

        var space = GetWorld3D().DirectSpaceState;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = detection_shape.Shape,
            Transform = detection_shape.GlobalTransform,
            CollideWithBodies = true,
            CollisionMask = 1 // слой игрока
        };

        var results = space.IntersectShape(query);
        foreach (var hit in results)
        {
            // hit — Godot.Collections.Dictionary; значение "collider" — Variant
            var collider_variant = hit["collider"];                 // Variant
            var collider_obj = collider_variant.AsGodotObject();    // Variant → GodotObject (может быть null)
            if (collider_obj is Node node && node.IsInGroup("Player"))
                return true;
        }
        return false;
    }

    private void PlayAttackAnimation()
    {
        anim_player.Play("Enemy/Battle", 0.2);
        anim_player.Play("Enemy/Hook");
        if (hit_box != null) hit_box.Monitoring = true;
        _has_hit_player_this_attack = false;
    }

    private void OnAnimationFinished(StringName animName)
    {
        if (!_is_attacking) return;

        if (animName == "Enemy/Hook")
        {
            _hook_phase = false;
            _has_hit_player_this_attack = false;            // Следующая атака (Cross) может снова ударить
            anim_player.Play("Enemy/Cross");
        }
        else if (animName == "Enemy/Cross")
        {
            _hook_phase = true;
            _has_hit_player_this_attack = false;            // Следующая атака (Hook) может снова ударить
            anim_player.Play("Enemy/Hook");
        }
    }

    // ── Урон и HP ──────────────────────────────────────────

    public void TakeDamage(float amount)
    {
        _current_hp = Mathf.Max(0, _current_hp - amount);
        GD.Print($"[Enemy] {Name} получил {amount} урона, HP: {_current_hp}/{max_hp}");

        // Модификаторы при низком HP
        float hp_ratio = _current_hp / max_hp;
        float speed_mult = Mathf.Lerp(0.5f, 1.0f, hp_ratio);   // при 0 HP — 50% скорости
        float damage_mult = Mathf.Lerp(0.6f, 1.0f, hp_ratio);  // при 0 HP — 60% урона

        // Применяем к текущей скорости и урону
        // (в TickRun и TickBattle используйте walk_speed * GetSpeedMultiplier())
    }

    public float GetSpeedMultiplier() => Mathf.Lerp(0.5f, 1.0f, _current_hp / max_hp);

    public float GetDamageMultiplier() => Mathf.Lerp(0.6f, 1.0f, _current_hp / max_hp);

    // ── Остальные методы ──────────────────────────────────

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

    public override void _ExitTree()
    {
        if (anim_player != null && IsInstanceValid(anim_player))
            anim_player.AnimationFinished -= OnAnimationFinished;
    }
}