using Godot;                                                    // Доступ к CharacterBody3D, Vector3, Input и т.д.

public partial class Player : CharacterBody3D                   // Корневой контроллер персонажа; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Player

    [Export] public Parameters_P player_p;                      // Ссылка на ресурс с параметрами игрока; назначается ТОЛЬКО в инспекторе (без fallback)

    [Export] public BattleSystem battle_system;                 // Ссылка на боевую систему; назначается в инспекторе
    [Export] public ActionGauge action_gauge;                   // Ссылка на шкалу действий; назначается в инспекторе

    [Export] public float selection_range;                      // Дистанция, на которой RayCast «видит» врага
    [Export] public float mouse_sensitivity;                    // Чувствительность мыши
    [Export] public int cameraLimitDeg;                         // Лимит наклона камеры вверх/вниз (градусы)
    [Export] public Node3D camera_pivot;                        // Узел-«шарнир» камеры, вращается от мыши
    [Export] public Camera3D camera_3D;                         // Сама камера
    [Export] public Node3D player;                              // Визуальная модель персонажа (её вращаем по направлению движения)
    [Export] public AnimationPlayer AnimPlayer;                 // AnimationPlayer — проигрывает анимации
    [Export] public RayCast3D EnemyRayCast;                     // RayCast3D — ищет врагов для target lock

    public Node3D selectedEnemy;                                // Враг под прицелом (подсвечен, но не залочен)
    public Node3D lockOnEnemy;                                  // Враг, на которого залочена камера
    public Vector3 direction;                                   // Текущее направление движения (runtime)

    public bool animationPause = false;                         // Флаг «паузы анимации»: если true — StateMachine не меняет состояние

    public bool isDodging = false;                              // Флаг «персонаж в кувырке»
    public Vector3 dodgeDirection;                              // Направление кувырка (фиксируется на время кувырка)

    public const int is_crouch = 0;                             // Константа-идентификатор позы «присед»
    public const int is_stand = 1;                             // Константа-идентификатор позы «стоя»

    public int pose = is_stand;                                 // Текущая поза персонажа (только вне боя: is_stand / is_crouch)
    public bool weapon_drawn = false;                           // Флаг «оружие в руках» (аналог is_battle); переключается по "Battle Mode"

    [Export] public float gamepad_sensitivity = 2.0f; // Чувствительность правого стика (градусов в секунду)
    [Export] public float gamepad_deadzone = 0.2f;    // Мёртвая зона стика

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        Input.SetMouseMode(Input.MouseModeEnum.Captured);       // Захватываем мышь
        _set_ray_cast_selection();                              // Настраиваем RayCast3D
    }                                                           // Закрываем тело метода _Ready

    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        _handle_gamepad_look(delta);
        _handle_movement();                                     // Читаем ввод и обновляем направление движения
        MoveAndSlide();                                         // Двигаем тело с учётом коллизий

        if (lockOnEnemy != null)                                // Если враг залочен
            _set_lock_on_camera();                              // Поворачиваем камеру к врагу
    }                                                           // Закрываем тело метода _PhysicsProcess

    public override void _Input(InputEvent @event)              // Вызывается на каждое событие ввода
    {                                                           // Открываем тело метода _Input
        if (@event.IsActionPressed("Battle Mode"))
        {
            GD.Print($"[Player] weapon_drawn = {weapon_drawn}"); // ← добавьте эту строку
        }
        if (@event.IsActionPressed("ui_cancel"))                // Если нажат Esc
            GetTree().Quit();                                   // Выходим из игры

        if (@event.IsActionPressed("Battle Mode"))              // Если нажата кнопка переключения боевого режима
            weapon_drawn = !weapon_drawn;                       // Переключаем флаг «оружие в руках» (вход/выход из боя)

        if (lockOnEnemy == null)                                // Если враг не залочен
            _handle_lookup(@event);                             // Вращаем камеру от мыши

        var eRot = EnemyRayCast.Rotation;                       // Копируем вращение RayCast3D
        eRot.Y = camera_pivot.Rotation.Y;                       // Поворачиваем луч вслед за камерой по горизонтали
        EnemyRayCast.Rotation = eRot;                           // Применяем вращение

        _check_current_enemy();                                 // Обновляем selectedEnemy по результату луча

        if (Input.IsActionJustPressed("Target Lock") && lockOnEnemy == null && selectedEnemy != null) // Захват цели: враг под прицелом, ещё не залочен
        {                                                       // Открываем блок if
            lockOnEnemy = selectedEnemy;                        // Запоминаем врага как залоченного
            lockOnEnemy.Call("_lock_on", true);                 // Уведомляем врага (_lock_on(true))
        }                                                       // Закрываем блок if
        else if (Input.IsActionJustPressed("Target Lock") && lockOnEnemy != null) // Снятие захвата
        {                                                       // Открываем блок else if
            lockOnEnemy.Call("_lock_on", false);                // Уведомляем врага (_lock_on(false))
            lockOnEnemy = null;                                 // Сбрасываем ссылку
        }                                                       // Закрываем блок else if

        if (direction == Vector3.Zero)                          // Если персонаж стоит на месте
        {                                                       // Открываем блок if
            if (Input.IsActionJustPressed("Crouch") && !weapon_drawn) // Если нажат Crouch И мы НЕ в боевом режиме (в бою присед заблокирован)
            {                                                   // Открываем вложенный if
                pose = (pose == is_stand) ? is_crouch : is_stand; // Переключаем позу: стоя ↔ присед
            }                                                   // Закрываем вложенный if
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода _Input

    private void _check_current_enemy()                         // Определяет, на какого врага наведён прицел
    {                                                           // Открываем тело метода
        if (lockOnEnemy != null) return;                        // Если враг уже залочен — не трогаем selectedEnemy

        var collider = EnemyRayCast.IsColliding() ? EnemyRayCast.GetCollider() : null; // Получаем объект под лучом

        if (collider is Node node && node.Name.ToString().Contains("Enemy")) // Если это Node и в имени есть "Enemy"
        {                                                       // Открываем блок if
            selectedEnemy = collider as Node3D;                 // Запоминаем как выбранного врага
            selectedEnemy?.Call("_selected", true);             // Уведомляем врага (_selected(true)) — подсветка
        }                                                       // Закрываем блок if
        else                                                    // Иначе
        {                                                       // Открываем блок else
            selectedEnemy?.Call("_selected", false);            // Снимаем подсветку с предыдущего
            selectedEnemy = null;                               // Обнуляем ссылку
        }                                                       // Закрываем блок else
    }                                                           // Закрываем тело метода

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
        EnemyRayCast.AddException(this);                        // Игрок не должен попадать в свой же луч
        EnemyRayCast.TargetPosition = new Vector3(0, 0, selection_range); // Длина и направление луча
    }                                                           // Закрываем тело метода

    private void _handle_movement()                             // Читает ввод и поворачивает модель в сторону движения
    {                                                           // Открываем тело метода
        var input_dir = Input.GetVector("Move Left", "Move Right", "Move Forward", "Move Backward"); // 2D-вектор ввода
        direction = (camera_3D.GlobalTransform.Basis * new Vector3(input_dir.X, 0, input_dir.Y)).Normalized(); // Мировое направление относительно камеры (нормализовано)

        if (direction != Vector3.Zero)                          // Если персонаж движется
        {                                                       // Открываем блок if
            var targetAngle = Mathf.Atan2(direction.X, direction.Z); // Целевой угол поворота модели (БЕЗ вычитания player.Rotation.Y — иначе модель останавливается на половине угла)
            var pRot = player.Rotation;                         // Копируем текущее вращение модели
            pRot.Y = Mathf.LerpAngle(pRot.Y, targetAngle, 0.1f); // Плавно интерполируем к целевому углу
            player.Rotation = pRot;                             // Применяем
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода

    private void _set_lock_on_camera()                          // Удерживает камеру направленной на залоченного врага
    {                                                           // Открываем тело метода
        camera_pivot.LookAt(lockOnEnemy.GlobalPosition);        // Поворачиваем camera_pivot к врагу
        var rot = camera_pivot.Rotation;                        // Копируем вращение
        rot.X = -0.68f;                                         // Фиксируем наклон (~ -39°), чтобы враг был в кадре
        camera_pivot.Rotation = rot;                            // Применяем
    }                                                           // Закрываем тело метода

}                                                               // Закрываем тело класса Player                                                         // Закрываем тело класса Player
