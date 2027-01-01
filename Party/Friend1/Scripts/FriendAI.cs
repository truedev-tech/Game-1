using Godot;                                                    // Доступ к CharacterBody3D, Area3D, RayCast3D, AnimationPlayer, [Export]
using System.Collections.Generic;                              // Нужен для List<Node3D> и перебора групп/массивов

public partial class FriendAI : CharacterBody3D                // Сопартиец (Friend1) — физическое тело с ИИ; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса FriendAI

    // ── Экспортируемые ссылки (назначаются в инспекторе Friend1) ──
    [Export] public CharacterStats stats;                       // Характеристики (раса, класс, уровень, ранг) → MaxHP, MaxStamina, Speed, PhysicalDamage, PhysicalDefense
    [Export] public string companion_name = "Friend1";          // Имя сопартийца для PartyList и SubMenu_Party
    [Export] public AnimationPlayer anim_player;                // AnimationPlayer сопартийца
    [Export] public Area3D hitbox;                              // Area3D для нанесения урона врагам во время атаки
    [Export] public CollisionShape3D hitbox_shape;              // Дочерний CollisionShape3D у hitbox (сфера)
    [Export] public RayCast3D enemy_raycast;                    // RayCast3D для «наведения»/приоритетной цели
    [Export] public ActionGauge action_gauge;                   // Собственная шкала действий (аналог ATB) — тратится на Special Moves и начисляется за попадания
    [Export] public Godot.Collections.Array<SpecialMoveData> special_moves = new(); // Умения (например, Berserk.tres)

    // ── Атаки (AttackData) — вариант Б ─────────────────────────
    [Export] public AttackData hook_attack;                     // Первая атака комбо (Hook): damage, action_gain_on_hit, hit_range, anim_name
    [Export] public AttackData cross_attack;                    // Вторая атака комбо (Cross): damage, action_gain_on_hit, hit_range, anim_name

    // ── Экспортируемые имена анимаций (fallback, если AttackData.anim_name пуст) ──
    [Export] public string idle_anim = "Idle";                  // Анимация покоя
    [Export] public string walk_anim = "Walk";                  // Анимация ходьбы
    [Export] public string run_anim = "Run";                    // Анимация бега
    [Export] public string battle_anim = "Battle";              // Боевая стойка
    [Export] public string hook_anim = "Hook";                  // Fallback-имя анимации Hook
    [Export] public string cross_anim = "Cross";                // Fallback-имя анимации Cross
    [Export] public string roll_anim = "Roll";                  // Анимация уклонения

    // ── Поведенческие параметры ────────────────────────────────
    [Export] public float follow_distance = 3.0f;               // Дистанция, с которой сопартиец перестаёт догонять игрока в Follow
    [Export] public float combat_trigger_range = 3.0f;          // Радиус обнаружения врага
    [Export] public float attack_range = 2.0f;                  // Дистанция, с которой начинается атака
    [Export] public float evade_cooldown = 5.0f;                // Кулдаун уклонения (сек)
    [Export] public float evade_duration = 0.55f;               // Длительность уклонения (сек)
    [Export] public float evade_distance = 3.0f;                // Дистанция уклонения (м)
    [Export] public float walk_speed_mult = 0.5f;               // Множитель скорости ходьбы (от stats.Speed)
    [Export] public float stamina_drain_run = 15.0f;            // Трата выносливости в секунду при беге
    [Export] public float stamina_drain_evade = 25.0f;          // Разовая трата выносливости за уклонение
    [Export] public float stamina_regen = 10.0f;                // Восстановление выносливости в секунду
    [Export] public float attack_radius = 2.0f;                 // Fallback-радиус сферы hitbox, если в AttackData.hit_range = 0
    [Export] public float fallback_damage_multiplier = 1.0f;    // Умножитель урона, если AttackData не назначен (1.0 = 100% PhysicalDamage)

    // ── Вычисляемые из stats (только чтение) ───────────────────
    private float MaxHP => stats?.MaxHP ?? 100.0f;              // Максимум HP
    private float MaxStamina => stats?.MaxStamina ?? 100.0f;    // Максимум выносливости
    private float RunSpeed => stats?.Speed ?? 5.0f;             // Скорость бега
    private float WalkSpeed => RunSpeed * walk_speed_mult;      // Скорость ходьбы
    private float PhysicalDamage => stats?.PhysicalDamage ?? 10.0f; // Базовый физ. урон
    private float PhysicalDefense => stats?.PhysicalDefense ?? 0.0f; // Физ. защита

    // ── Состояние FSM ──────────────────────────────────────────
    private enum State { Follow, Combat, Attack, Evade }        // Состояния поведения
    private State _state = State.Follow;                        // Текущее состояние
    private float _state_timer = 0.0f;                          // Таймер в текущем состоянии
    private float _evade_timer = 0.0f;                          // Таймер кулдауна уклонения
    private float _evade_elapsed = 0.0f;                        // Прошедшее время текущего уклонения
    private Vector3 _evade_dir;                                 // Направление текущего уклонения

    // ── Runtime-состояние ──────────────────────────────────────
    private float _current_hp;                                  // Текущее HP
    private float _current_stamina;                             // Текущая выносливость
    private bool _is_dead = false;                              // Флаг смерти
    private Player _player;                                     // Ссылка на игрока
    private Node3D _target_enemy;                               // Текущая цель
    private Node3D _priority_target;                            // Приоритетная цель из меню Party
    private bool _auto_mode = false;                            // Автоматический режим

    // ── Атака (Hook → Cross) ───────────────────────────────────
    private bool _is_attacking = false;                         // Идёт ли атака
    private bool _hook_phase = true;                            // true = сейчас Hook, false = Cross
    private bool _has_hit_this_attack = false;                  // Защита от повторного урона за одну атаку
    private float _attack_cooldown = 0.0f;                      // Пауза между сериями атак

    // ── Special Move ───────────────────────────────────────────
    private SpecialMoveData _active_special_move;               // Активное умение
    private float _special_move_timer = 0.0f;                   // Остаток времени действия умения

    // ── Публичный API для UI и меню ────────────────────────────
    public float CurrentHP => _current_hp;                      // Текущее HP
    public float CurrentStamina => _current_stamina;            // Текущая выносливость
    public float ActionGaugeValue => action_gauge?.Current ?? 0.0f; // Текущая шкала действий
    public bool AutoMode => _auto_mode;                         // Режим автоматизации
    public Godot.Collections.Array<SpecialMoveData> SpecialMoves => special_moves; // Умения
    public bool IsDead => _is_dead;                             // Флаг смерти

    public float DamageMultiplier => _active_special_move?.damage_multiplier ?? 1.0f;   // Множитель исходящего урона
    public float DefenseMultiplier => _active_special_move?.defense_multiplier ?? 1.0f; // Множитель входящего урона
    public float SpeedMultiplier => _active_special_move?.speed_multiplier ?? 1.0f;     // Множитель скорости

    // ── Хелперы выбора атаки/анимации ──────────────────────────
    private AttackData CurrentAttackData => _hook_phase ? hook_attack : cross_attack; // Текущая фаза атаки (Hook или Cross)

    private string GetHookAnimName() => !string.IsNullOrEmpty(hook_attack?.anim_name) ? hook_attack.anim_name : hook_anim;   // Имя Hook-анимации: из AttackData или fallback
    private string GetCrossAnimName() => !string.IsNullOrEmpty(cross_attack?.anim_name) ? cross_attack.anim_name : cross_anim; // Имя Cross-анимации

    private float GetAttackRange()                              // Радиус атаки: из AttackData.hit_range, если > 0, иначе attack_radius
    {
        AttackData a = CurrentAttackData;
        if (a != null && a.hit_range > 0.0f) return a.hit_range;
        return attack_radius;
    }

    private float GetAttackDamage()                             // Итоговый урон текущей атаки (AttackData.damage — множитель: 1.0 = 100% от PhysicalDamage)
    {
        AttackData a = CurrentAttackData;
        float mult = a != null ? a.damage : fallback_damage_multiplier; // Если AttackData нет — fallback
        return mult * PhysicalDamage * DamageMultiplier;
    }

    private float GetActionGainOnHit()                          // Сколько шкалы действий даёт попадание текущей атакой
    {
        AttackData a = CurrentAttackData;
        return a != null ? a.action_gain_on_hit : 0.0f;
    }

    public override void _EnterTree()                           // Вызывается при добавлении узла в дерево
    {
        AddToGroup("Friend");                                   // Группа "Friend" — по ней UI/меню находят сопартийцев
    }

    public override void _Ready()                               // Вызывается один раз при готовности узла
    {
        if (stats != null) stats.Recalculate();                 // Пересчёт итоговых статов
        else GD.PushError("FriendAI: stats не назначен — используются дефолтные значения.");

        _current_hp = MaxHP;                                    // Стартовое HP
        _current_stamina = MaxStamina;                          // Стартовая выносливость

        if (anim_player != null)
            anim_player.AnimationFinished += OnAnimationFinished; // Подписка один раз

        foreach (var node in GetTree().GetNodesInGroup("Player"))
        {
            if (node is Player p) { _player = p; break; }
        }
        if (_player == null)
            GD.PushError("FriendAI: Player не найден в группе 'Player'.");

        if (hitbox != null)
        {
            hitbox.Monitoring = false;                          // Выключен до атаки
            hitbox.CollisionLayer = 3;                          // Слой hitbox
            hitbox.CollisionMask = 2;                           // Ищет только Enemy (2)
        }
        ConfigureHitboxShape(attack_radius);                    // Настраиваем сферу под стартовый радиус
        ConfigureRaycast();                                     // Настраиваем RayCast3D
        PlayAnim(idle_anim);                                    // Стартуем с Idle

        if (hook_attack == null || cross_attack == null)
            GD.PushError("FriendAI: hook_attack/cross_attack не назначены — используется fallback-урон.");
    }

    public override void _ExitTree()                            // Вызывается при удалении узла из дерева
    {
        if (anim_player != null && IsInstanceValid(anim_player))
            anim_player.AnimationFinished -= OnAnimationFinished; // Отписка
    }

    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {
        float dt = (float)delta;

        if (_is_dead)                                           // Если мёртв
        {
            Velocity = new Vector3(0, Velocity.Y, 0);           // Гасим горизонтальную скорость
            if (!IsOnFloor()) Velocity += new Vector3(0, -9.8f * dt, 0); // Гравитация
            MoveAndSlide();
            return;
        }

        if (!IsOnFloor()) Velocity += new Vector3(0, -9.8f * dt, 0); // Гравитация

        if (_evade_timer > 0.0f) _evade_timer -= dt;            // Кулдаун уклонения
        if (_attack_cooldown > 0.0f) _attack_cooldown -= dt;    // Кулдаун атак

        UpdateSpecialMove(dt);                                  // Таймер Special Move

        switch (_state)                                         // Поведение по состоянию
        {
            case State.Follow: TickFollow(dt); break;
            case State.Combat: TickCombat(dt); break;
            case State.Attack: TickAttack(dt); break;
            case State.Evade: TickEvade(dt); break;
        }

        if (_state == State.Attack && hitbox != null && hitbox.Monitoring && !_has_hit_this_attack) // Если в атаке и hitbox активен и удар ещё не нанесён
            ProcessHitboxHits();                                // Проверка попаданий и начисление шкалы

        MoveAndSlide();
    }

    // ── Состояния FSM ──────────────────────────────────────────

    private void TickFollow(float dt)                           // Следование за игроком
    {
        if (_player == null) { PlayAnim(idle_anim); return; }

        Vector3 dir = _player.GlobalPosition - GlobalPosition;
        dir.Y = 0;
        float dist = dir.Length();

        if (dist > follow_distance)                             // Догоняем шагом
        {
            Velocity = new Vector3(dir.Normalized().X * WalkSpeed, Velocity.Y, dir.Normalized().Z * WalkSpeed);
            PlayAnim(walk_anim);
            FaceDirection(dir);
        }
        else                                                    // Стоим рядом
        {
            Velocity = new Vector3(0, Velocity.Y, 0);
            PlayAnim(idle_anim);
        }

        RegenStamina(dt);

        bool player_in_battle = _player != null && _player.weapon_drawn; // Игрок в боевом режиме
        bool enemy_near = IsEnemyNearby(combat_trigger_range);  // Враг рядом
        bool has_priority = _priority_target != null && IsInstanceValid(_priority_target); // Есть приоритетная цель
        bool auto_with_enemy = _auto_mode && FindNearestEnemy(999.0f) != null; // Авто-режим и враг есть

        if (player_in_battle || enemy_near || has_priority || auto_with_enemy)
            ChangeState(State.Combat);
    }

    private void TickCombat(float dt)                           // Бой: выбор цели, сближение, уклонение
    {
        _target_enemy = ResolveTarget();
        if (_target_enemy == null)                             // Цели нет
        {
            Velocity = new Vector3(0, Velocity.Y, 0);
            RegenStamina(dt);
            bool still_danger = (_player != null && _player.weapon_drawn) || IsEnemyNearby(combat_trigger_range);
            if (!still_danger && !_auto_mode && (_priority_target == null || !IsInstanceValid(_priority_target)))
                ChangeState(State.Follow);
            else PlayAnim(idle_anim);
            return;
        }

        if (_auto_mode && _active_special_move == null)        // Авто-режим: пробуем Special Move
            TryAutoSpecialMove();

        Vector3 dir = _target_enemy.GlobalPosition - GlobalPosition;
        dir.Y = 0;
        float dist = dir.Length();

        if (_evade_timer <= 0.0f && dist < attack_range && _current_stamina >= stamina_drain_evade) // Уклонение
        {
            StartEvade(dir);
            return;
        }

        if (dist <= attack_range)                               // В зоне атаки
        {
            ChangeState(State.Attack);
            return;
        }

        Vector3 move = dir.Normalized();
        float speed = RunSpeed * SpeedMultiplier;
        if (_current_stamina > 0.0f)                           // Бежим
        {
            Velocity = new Vector3(move.X * speed, Velocity.Y, move.Z * speed);
            PlayAnim(run_anim);
            DrainStamina(stamina_drain_run * dt);
        }
        else                                                    // Идём шагом
        {
            Velocity = new Vector3(move.X * WalkSpeed, Velocity.Y, move.Z * WalkSpeed);
            PlayAnim(walk_anim);
        }
        FaceDirection(dir);
    }

    private void TickAttack(float dt)                           // Атака: серия Hook → Cross
    {
        Velocity = new Vector3(0, Velocity.Y, 0);

        if (_target_enemy == null || !IsInstanceValid(_target_enemy))
        {
            StopAttack();
            ChangeState(State.Combat);
            return;
        }

        Vector3 dir = _target_enemy.GlobalPosition - GlobalPosition;
        dir.Y = 0;
        FaceDirection(dir);

        float dist = dir.Length();
        if (dist > GetAttackRange() + 0.5f)                     // Цель отошла — догоняем
        {
            StopAttack();
            ChangeState(State.Combat);
            return;
        }

        if (!_is_attacking && _attack_cooldown <= 0.0f)         // Старт серии
        {
            _is_attacking = true;
            _hook_phase = true;                                 // Первая фаза — Hook
            _has_hit_this_attack = false;

            AttackData start_attack = hook_attack;              // Текущая AttackData для Hook
            if (start_attack != null && start_attack.is_atb && action_gauge != null) // Если Hook — ATB-атака
            {
                if (!action_gauge.TrySpend(start_attack.action_cost)) // Не хватило шкалы
                {
                    _is_attacking = false;                      // Отменяем старт
                    _attack_cooldown = 0.5f;
                    return;
                }
            }

            EnableHitbox(GetAttackRange());                     // Включаем hitbox с радиусом Hook
            PlayAnim(GetHookAnimName());                        // Анимация Hook (из AttackData.anim_name или fallback)
        }
    }

    private void TickEvade(float dt)                            // Уклонение
    {
        _evade_elapsed += dt;
        float t = Mathf.Clamp(_evade_elapsed / evade_duration, 0.0f, 1.0f);
        float speed = Mathf.Lerp(evade_distance / evade_duration, 0.0f, t);
        Velocity = new Vector3(_evade_dir.X * speed, Velocity.Y, _evade_dir.Z * speed);

        if (_evade_elapsed >= evade_duration)
        {
            _evade_timer = evade_cooldown;
            Velocity = new Vector3(0, Velocity.Y, 0);
            ChangeState(State.Combat);
        }
    }

    // ── Вспомогательные методы поведения ───────────────────────

    private void ChangeState(State new_state)
    {
        _state = new_state;
        _state_timer = 0.0f;
        if (new_state != State.Attack)
            StopAttack();
    }

    private void StartEvade(Vector3 dir_to_target)
    {
        Vector3 away = -dir_to_target.Normalized();
        Vector3 side = new Vector3(-dir_to_target.Z, 0, dir_to_target.X).Normalized();
        _evade_dir = (away + side).Normalized();
        _evade_elapsed = 0.0f;
        DrainStamina(stamina_drain_evade);
        PlayAnim(roll_anim);
        ChangeState(State.Evade);
    }

    private Node3D ResolveTarget()
    {
        if (_priority_target != null && IsInstanceValid(_priority_target) && !_priority_target.IsQueuedForDeletion())
            return _priority_target;

        if (_priority_target != null && (!IsInstanceValid(_priority_target) || _priority_target.IsQueuedForDeletion()))
            _priority_target = null;

        if (_auto_mode)
            return FindNearestEnemy(999.0f);

        return FindNearestEnemy(combat_trigger_range + attack_range);
    }

    private Node3D FindNearestEnemy(float max_dist)
    {
        Node3D nearest = null;
        float best = max_dist;
        foreach (var node in GetTree().GetNodesInGroup("Enemy"))
        {
            if (node is not Node3D enemy) continue;
            if (enemy.IsQueuedForDeletion()) continue;
            if (enemy.HasMethod("IsDead") && (bool)enemy.Call("IsDead")) continue;
            float d = GlobalPosition.DistanceTo(enemy.GlobalPosition);
            if (d < best) { best = d; nearest = enemy; }
        }
        return nearest;
    }

    private bool IsEnemyNearby(float range) => FindNearestEnemy(range) != null;

    private void FaceDirection(Vector3 dir)
    {
        dir.Y = 0;
        if (dir.Length() < 0.01f) return;
        LookAt(new Vector3(GlobalPosition.X + dir.X, GlobalPosition.Y, GlobalPosition.Z + dir.Z), Vector3.Up);
    }

    // ── Атака: hitbox, урон и начисление шкалы ─────────────────

    private void EnableHitbox(float radius)                     // Включение hitbox с настройкой радиуса
    {
        if (hitbox == null) return;
        ConfigureHitboxShape(radius);                           // Ставим радиус сферы
        hitbox.Monitoring = true;                               // Включаем мониторинг
    }

    private void StopAttack()
    {
        _is_attacking = false;
        _has_hit_this_attack = false;
        if (hitbox != null) hitbox.Monitoring = false;
        _attack_cooldown = 0.3f;
    }

    private void ProcessHitboxHits()                            // Проверка попаданий и начисление шкалы/урона
    {
        foreach (var body in hitbox.GetOverlappingBodies())
        {
            if (body is not Node3D enemy) continue;
            if (!enemy.IsInGroup("Enemy")) continue;
            if (enemy.HasMethod("IsDead") && (bool)enemy.Call("IsDead")) continue;

            float final_dmg = GetAttackDamage();                // Урон из AttackData (damage × PhysicalDamage × бафф)
            if (enemy.HasMethod("TakeDamage"))
                enemy.Call("TakeDamage", final_dmg);

            float gain = GetActionGainOnHit();                  // Прирост шкалы из AttackData
            if (action_gauge != null && gain > 0.0f)
            {
                action_gauge.Add(gain);                         // Начисляем шкалу действий
                GD.Print($"[FriendAI] {companion_name} +{gain:F1} к шкале (сейчас: {action_gauge.Current:F1})");
            }

            _has_hit_this_attack = true;
            GD.Print($"[FriendAI] {companion_name} ударил {enemy.Name} на {final_dmg:F1}");
            break;
        }
    }

    private void OnAnimationFinished(StringName anim_name)      // Обработка окончания Hook/Cross
    {
        if (_state != State.Attack || !_is_attacking) return;

        string hookName = GetHookAnimName();
        string crossName = GetCrossAnimName();

        if (anim_name == hookName)                              // Hook завершён → Cross
        {
            _hook_phase = false;
            _has_hit_this_attack = false;

            AttackData cross = cross_attack;
            if (cross != null && cross.is_atb && action_gauge != null) // ATB-атака
            {
                if (!action_gauge.TrySpend(cross.action_cost))
                {
                    StopAttack();
                    ChangeState(State.Combat);
                    return;
                }
            }

            EnableHitbox(GetAttackRange());                     // Обновляем радиус под Cross
            PlayAnim(crossName);
        }
        else if (anim_name == crossName)                        // Cross завершён → снова Hook, если цель рядом
        {
            if (_target_enemy != null && IsInstanceValid(_target_enemy)
                && GlobalPosition.DistanceTo(_target_enemy.GlobalPosition) <= attack_range + 0.5f)
            {
                _hook_phase = true;
                _has_hit_this_attack = false;

                AttackData hook = hook_attack;
                if (hook != null && hook.is_atb && action_gauge != null)
                {
                    if (!action_gauge.TrySpend(hook.action_cost))
                    {
                        StopAttack();
                        ChangeState(State.Combat);
                        return;
                    }
                }

                EnableHitbox(GetAttackRange());
                PlayAnim(hookName);
            }
            else
            {
                StopAttack();
                ChangeState(State.Combat);
            }
        }
    }

    // ── Special Move ───────────────────────────────────────────

    public bool TryActivateSpecialMove(SpecialMoveData move)
    {
        if (move == null || action_gauge == null) return false;
        if (!action_gauge.TrySpend(move.action_cost)) return false;

        _active_special_move = move;
        _special_move_timer = move.duration;

        if (move.heal_amount > 0.0f)
            _current_hp = Mathf.Min(_current_hp + move.heal_amount, MaxHP);

        if (!string.IsNullOrEmpty(move.anim_name))
            PlayAnim(move.anim_name);

        GD.Print($"[FriendAI] {companion_name} активировал {move.display_name} (урон x{move.damage_multiplier}, защита x{move.defense_multiplier}, {move.duration} сек)");

        if (move.duration <= 0.0f) _active_special_move = null;
        return true;
    }

    private bool TryAutoSpecialMove()
    {
        if (_active_special_move != null) return false;
        if (action_gauge == null) return false;
        foreach (var move in special_moves)
        {
            if (move == null) continue;
            if (action_gauge.Current >= move.action_cost)
                return TryActivateSpecialMove(move);
        }
        return false;
    }

    private void UpdateSpecialMove(float dt)
    {
        if (_active_special_move == null) return;
        _special_move_timer -= dt;
        if (_special_move_timer <= 0.0f)
        {
            GD.Print($"[FriendAI] {companion_name}: эффект {_active_special_move.display_name} завершён.");
            _active_special_move = null;
            _special_move_timer = 0.0f;
        }
    }

    // ── Урон по сопартийцу и HP ────────────────────────────────

    public void TakeDamage(float amount)
    {
        if (_is_dead) return;

        float def_red = 100.0f / (100.0f + PhysicalDefense);
        float final = amount * DefenseMultiplier * def_red;

        _current_hp = Mathf.Max(0.0f, _current_hp - final);
        GD.Print($"[FriendAI] {companion_name} получил {final:F1} (вход {amount:F1}), HP: {_current_hp:F1}/{MaxHP:F1}");

        if (_current_hp <= 0.0f)
            Die();
    }

    private void Die()
    {
        _is_dead = true;
        StopAttack();
        PlayAnim(idle_anim);
        GD.Print($"[FriendAI] {companion_name} погиб.");
    }

    // ── Стамина ────────────────────────────────────────────────

    private void DrainStamina(float amount)
    {
        _current_stamina = Mathf.Max(0.0f, _current_stamina - amount);
    }

    private void RegenStamina(float dt)
    {
        _current_stamina = Mathf.Min(MaxStamina, _current_stamina + stamina_regen * dt);
    }

    // ── Команды из Sub Menu (Party) ────────────────────────────

    public void ToggleAutoMode()
    {
        _auto_mode = !_auto_mode;
        if (_auto_mode) _priority_target = null;
        GD.Print($"[FriendAI] {companion_name} auto: {_auto_mode}");
    }

    public void CommandAttackTarget(Node3D enemy)
    {
        if (enemy == null || !IsInstanceValid(enemy)) return;
        _priority_target = enemy;
        _auto_mode = false;

        if (enemy_raycast != null)
            enemy_raycast.LookAt(enemy.GlobalPosition, Vector3.Up);

        ChangeState(State.Combat);
        GD.Print($"[FriendAI] {companion_name} назначена цель: {enemy.Name}");
    }

    // ── Настройка hitbox/raycast и анимации ────────────────────

    private void ConfigureHitboxShape(float radius)             // Настройка сферы hitbox под радиус
    {
        if (hitbox_shape?.Shape is SphereShape3D sphere)
        {
            var dup = (SphereShape3D)sphere.Duplicate();
            dup.Radius = radius > 0.0f ? radius : attack_radius;
            hitbox_shape.Shape = dup;
        }
    }

    private void ConfigureRaycast()
    {
        if (enemy_raycast == null) return;
        enemy_raycast.CollisionMask = 2;
        enemy_raycast.TargetPosition = new Vector3(0, 0, 5.0f);
        enemy_raycast.Enabled = true;
    }

    private void PlayAnim(string anim_name)
    {
        if (anim_player == null || string.IsNullOrEmpty(anim_name)) return;
        if (anim_player.CurrentAnimation == anim_name) return;
        if (!anim_player.HasAnimation(anim_name)) return;
        anim_player.Play(anim_name);
    }

}