using Godot;                                                    // Доступ к CharacterBody3D, Vector3, Input и т.д.

public partial class Player : CharacterBody3D                   // Корневой контроллер персонажа; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Player

    [Export] public Parameters_P player_p;                      // Ссылка на ресурс с параметрами игрока; назначается в инспекторе

    [Export] public BattleSystem battle_system;                 // Ссылка на боевую систему; назначается в инспекторе
    [Export] public ActionGauge action_gauge;                   // Ссылка на шкалу действий; назначается в инспекторе

    [Export] public float selection_range = -20.0f;             // Дистанция, на которой RayCast «видит» врага
    [Export] public float mouse_sensitivity = 0.003f;           // Чувствительность мыши
    [Export] public float gamepad_sensitivity = 2.0f;           // Чувствительность правого стика (градусов в секунду)
    [Export] public float gamepad_deadzone = 0.2f;              // Мёртвая зона стика
    [Export] public int cameraLimitDeg = 40;                    // Лимит наклона камеры вверх/вниз (градусы)
    [Export] public Node3D camera_pivot;                        // Узел-«шарнир» камеры, вращается от мыши
    [Export] public Camera3D camera_3D;                         // Сама камера
    [Export] public Node3D player;                              // Визуальная модель персонажа (её вращаем по направлению движения)
    [Export] public AnimationPlayer AnimPlayer;                 // AnimationPlayer — проигрывает анимации
    [Export] public RayCast3D EnemyRayCast;                     // RayCast3D — ищет врагов для target lock
    [Export] public Player_Interface player_interface;          // Ссылка на UI-интерфейс игрока (HealthBar, stamina); назначается в инспекторе

    public Node3D selectedEnemy;                                // Враг под прицелом (подсвечен, но не залочен)
    public Node3D lockOnEnemy;                                  // Враг, на которого залочена камера

    public Vector3 direction;                                   // Текущее направление движения (runtime)
    public Vector3 dodgeDirection;                              // Направление кувырка (фиксируется на время кувырка)

    public bool animationPause = false;                         // Флаг «паузы анимации»: если true — StateMachine не меняет состояние
    public bool isDodging = false;                              // Флаг «персонаж в кувырке»
    public bool IsAlive => player_interface != null && player_interface.hp > 0.0f;
    public bool weapon_drawn = false;                           // Флаг «оружие в руках»; переключается по "Battle Mode"

    public const int is_crouch = 0;                             // Константа-идентификатор позы «присед»
    public const int is_stand = 1;                             // Константа-идентификатор позы «стоя»
    public int pose = is_stand;                                 // Текущая поза персонажа (только вне боя: is_stand / is_crouch)

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        Input.SetMouseMode(Input.MouseModeEnum.Captured);       // Захватываем мышь
        _set_ray_cast_selection();                              // Настраиваем RayCast3D
    }                                                           // Закрываем тело метода _Ready

    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        _handle_gamepad_look(delta);                            // Вращение камеры стиком
        _handle_movement();                                     // Читаем ввод и обновляем направление движения
        MoveAndSlide();                                         // Двигаем тело с учётом коллизий

        if (lockOnEnemy != null && IsInstanceValid(lockOnEnemy)) // Если враг залочен и узел ещё существует
            _set_lock_on_camera();                              // Поворачиваем камеру к врагу
    }                                                           // Закрываем тело метода _PhysicsProcess

    public override void _Input(InputEvent @event)              // Вызывается на каждое событие ввода
    {                                                           // Открываем тело метода _Input
        if (@event.IsActionPressed("ui_cancel"))                // Если нажат Esc
            GetTree().Quit();                                   // Выходим из игры

        if (@event.IsActionPressed("Battle Mode"))              // Если нажата кнопка переключения боевого режима
            weapon_drawn = !weapon_drawn;                       // Переключаем флаг «оружие в руках»

        if (lockOnEnemy == null)                                // Если враг не залочен
            _handle_lookup(@event);                             // Вращаем камеру от мыши

        if (EnemyRayCast != null)                               // Защита: RayCast должен существовать
        {                                                       // Открываем блок if
            var eRot = EnemyRayCast.Rotation;                   // Копируем вращение RayCast3D
            eRot.Y = camera_pivot.Rotation.Y;                   // Поворачиваем луч вслед за камерой по горизонтали
            EnemyRayCast.Rotation = eRot;                       // Применяем вращение
        }                                                       // Закрываем блок if

        _check_current_enemy();                                 // Обновляем selectedEnemy по результату луча

        if (Input.IsActionJustPressed("Target Lock") && lockOnEnemy == null && selectedEnemy != null) // Захват цели
        {                                                       // Открываем блок if
            lockOnEnemy = selectedEnemy;                        // Запоминаем врага как залоченного
            CallEnemyMethod(lockOnEnemy, "_lock_on", true);     // Уведомляем врага (_lock_on(true)), если метод есть
        }                                                       // Закрываем блок if
        else if (Input.IsActionJustPressed("Target Lock") && lockOnEnemy != null) // Снятие захвата
        {                                                       // Открываем блок else if
            CallEnemyMethod(lockOnEnemy, "_lock_on", false);    // Уведомляем врага (_lock_on(false)), если метод есть
            lockOnEnemy = null;                                 // Сбрасываем ссылку
        }                                                       // Закрываем блок else if

        if (direction == Vector3.Zero)                          // Если персонаж стоит на месте
        {                                                       // Открываем блок if
            if (Input.IsActionJustPressed("Crouch") && !weapon_drawn) // Если нажат Crouch И мы НЕ в боевом режиме
            {                                                   // Открываем вложенный if
                pose = (pose == is_stand) ? is_crouch : is_stand; // Переключаем позу: стоя ↔ присед
            }                                                   // Закрываем вложенный if
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода _Input

    private void _check_current_enemy()                         // Определяет, на какого врага наведён прицел
    {                                                           // Открываем тело метода
        if (lockOnEnemy != null) return;                        // Если враг уже залочен — не трогаем selectedEnemy
        if (EnemyRayCast == null) return;                       // Защита: если RayCast не назначен — выходим

        var collider = EnemyRayCast.IsColliding() ? EnemyRayCast.GetCollider() : null; // Получаем объект под лучом

        if (collider is Node node && node.Name.ToString().Contains("Enemy")) // Если это Node и в имени есть "Enemy"
        {                                                       // Открываем блок if
            selectedEnemy = collider as Node3D;                 // Запоминаем как выбранного врага
            CallEnemyMethod(selectedEnemy, "_selected", true);  // Уведомляем врага (_selected(true)), если метод есть
        }                                                       // Закрываем блок if
        else                                                    // Иначе
        {                                                       // Открываем блок else
            CallEnemyMethod(selectedEnemy, "_selected", false); // Снимаем подсветку с предыдущего (если метод есть)
            selectedEnemy = null;                               // Обнуляем ссылку
        }                                                       // Закрываем блок else
    }                                                           // Закрываем тело метода

    private void CallEnemyMethod(Node enemy, string method, bool value) // Безопасный вызов метода у врага
    {                                                           // Открываем тело метода CallEnemyMethod
        if (enemy == null || !IsInstanceValid(enemy)) return;   // Если враг null или узел уже удалён — выходим
        if (!enemy.HasMethod(method)) return;                   // Если у врага нет такого метода (например, скрипт не загрузился) — выходим
        enemy.Call(method, value);                              // Вызываем метод с аргументом bool
    }                                                           // Закрываем тело метода CallEnemyMethod

    private void _handle_lookup(InputEvent @event)              // Вращает камеру от движения мыши
    {                                                           // Открываем тело метода
        if (@event is InputEventMouseMotion mm)                 // Если это движение мыши
        {                                                       // Открываем блок if
            var rot = camera_pivot.Rotation;                    // Копируем вращение
            rot.Y -= mm.Relative.X * mouse_sensitivity;         // Горизонтальный поворот
            camera_pivot.Rotation = rot;                        // Применяем

            rot = camera_pivot.Rotation;                        // Копируем обновлённое вращение
            rot.X -= mm.Relative.Y * mouse_sensitivity;         // Вертикальный поворот
            float limitRadians = Mathf.DegToRad(cameraLimitDeg); // Лимит в радианах
            rot.X = Mathf.Clamp(rot.X, -limitRadians, limitRadians); // Ограничиваем наклон
            camera_pivot.Rotation = rot;                        // Применяем
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода

    private void _handle_gamepad_look(double delta)
    {
        Vector2 look_dir = Input.GetVector("Look Left", "Look Right", "Look Up", "Look Down"); // X: влево/вправо, Y: вверх/вниз

        if (look_dir.Length() < gamepad_deadzone) // Если стик в мёртвой зоне — ничего не делаем
            return;

        // Горизонталь: вращаем camera_pivot по Y
        var rot = camera_pivot.Rotation;
        rot.Y -= look_dir.X * gamepad_sensitivity * (float)delta;
        camera_pivot.Rotation = rot;

        // Вертикаль: вращаем camera_pivot по X с ограничением
        rot = camera_pivot.Rotation;
        rot.X -= look_dir.Y * gamepad_sensitivity * (float)delta;
        float limitRadians = Mathf.DegToRad(cameraLimitDeg);
        rot.X = Mathf.Clamp(rot.X, -limitRadians, limitRadians);
        camera_pivot.Rotation = rot;
    }

    private void _set_ray_cast_selection()                      // Настраивает RayCast3D для поиска врагов
    {                                                           // Открываем тело метода
        if (EnemyRayCast == null) return;                       // Защита: если RayCast не назначен — выходим
        EnemyRayCast.AddException(this);                        // Игрок не должен попадать в свой же луч
        EnemyRayCast.TargetPosition = new Vector3(0, 0, selection_range); // Длина и направление луча
    }                                                           // Закрываем тело метода

    private void _handle_movement()                             // Читает ввод и поворачивает модель в сторону движения
    {                                                           // Открываем тело метода
        var input_dir = Input.GetVector("Move Left", "Move Right", "Move Forward", "Move Backward"); // 2D-вектор ввода
        direction = (camera_3D.GlobalTransform.Basis * new Vector3(input_dir.X, 0, input_dir.Y)).Normalized(); // Мировое направление относительно камеры

        if (direction != Vector3.Zero)                          // Если персонаж движется
        {                                                       // Открываем блок if
            var targetAngle = Mathf.Atan2(direction.X, direction.Z); // Целевой угол поворота модели
            var pRot = player.Rotation;                         // Копируем текущее вращение модели
            pRot.Y = Mathf.LerpAngle(pRot.Y, targetAngle, 0.1f); // Плавно интерполируем к целевому углу
            player.Rotation = pRot;                             // Применяем
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода

    private void _set_lock_on_camera()                          // Удерживает камеру направленной на залоченного врага
    {                                                           // Открываем тело метода
        if (lockOnEnemy == null || !IsInstanceValid(lockOnEnemy)) return; // Защита: враг должен существовать
        camera_pivot.LookAt(lockOnEnemy.GlobalPosition);        // Поворачиваем camera_pivot к врагу
        var rot = camera_pivot.Rotation;                        // Копируем вращение
        rot.X = -0.68f;                                         // Фиксируем наклон (~ -39°), чтобы враг был в кадре
        camera_pivot.Rotation = rot;                            // Применяем
    }                                                           // Закрываем тело метода

    public void TakeDamage(float amount)
    {
        if (!IsAlive) return;                               // Если игрок уже мёртв — не наносим урон

        float defense_mult = battle_system?.DefenseMultiplier ?? 1.0f;
        float final = amount * defense_mult;

        if (player_interface?.health_bar != null)
            player_interface.health_bar.Spend(final);
        else
            GD.PushError("Player.TakeDamage: health_bar не найден в Player_Interface.");

        GD.Print($"[Player] получил {final} урона (защита x{defense_mult}), HP: {player_interface?.hp:F0}/{player_interface?.parameters_p.max_hp:F0}");

        if (!IsAlive)
        {
            // TODO: смерть игрока
            GD.Print("[Player] Погиб.");
        }
    }

    public void Heal(float amount)
    {
        player_interface.health_bar.Value = Mathf.Min(player_interface.health_bar.Value + amount, player_interface.health_bar.MaxValue);
    }
}                                                               // Закрываем тело класса Player
