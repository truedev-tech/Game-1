using Godot;                                                    // Подключаем пространство имён Godot — даёт доступ ко всем классам движка (Node3D, Vector3, Input и т.д.)

public partial class Player : CharacterBody3D                   // Объявляем класс Player, наследующий CharacterBody3D; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса
    [Export] public Parameters_P player_p;                               // Ссылка на ресурс с параметрами игрока (скорость, гравитация и т.д.); public — чтобы State-скрипты могли обращаться к player.player_p

    [Export] public float selection_range;                      // Экспортируемая переменная: дистанция, на которой RayCast «видит» врага для выбора цели
    [Export] public float mouse_sensitivity;                    // Экспортируемая переменная: чувствительность мыши при вращении камеры
    [Export] public int cameraLimitDeg;                         // Экспортируемая переменная: максимальный угол наклона камеры вверх/вниз в градусах
    [Export] public Node3D camera_pivot;                        // Экспортируемая ссылка на узел-«шарнир» камеры, который вращается от мыши
    [Export] public Camera3D camera_3D;                         // Экспортируемая ссылка на саму камеру; нужна для вычисления направления движения относительно взгляда
    [Export] public Node3D player;                              // Экспортируемая ссылка на визуальную модель персонажа (её вращаем по направлению движения)
    [Export] public AnimationPlayer AnimPlayer;                 // Экспортируемая ссылка на AnimationPlayer — проигрывает анимации персонажа
    [Export] public RayCast3D EnemyRayCast;                     // Экспортируемая ссылка на RayCast3D — «луч», который ищет врагов перед камерой

    public Node3D selectedEnemy;                                // Враг, на которого сейчас наведён прицел (подсвечен, но ещё не залочен)
    public Node3D lockOnEnemy;                                  // Враг, на которого игрок залочил камеру (следит за ним постоянно)
    public Vector3 direction;                                   // Текущее направление движения персонажа в мировых координатах (нормализованный вектор)

    public bool animationPause = false;                         // Флаг «паузы анимации»: если true — StateMachine не меняет состояние (например, во время катсцены или удара)

    public bool isDodging = false;                              // Флаг «персонаж сейчас в кувырке»; во время кувырка направление фиксируется
    public Vector3 dodgeDirection;                              // Направление, в котором был начат кувырок (сохраняется, чтобы кувырок шёл по прямой)

    public const int is_crouch = 0;                             // Константа-идентификатор позы «присед» (значение 0)
    public const int is_stand = 1;                             // Константа-идентификатор позы «стоя» (значение 1)
    public const int is_battle = 2;                             // Константа-идентификатор позы «боевая стойка» (значение 2)

    public int pose = is_stand;                                 // Текущая поза персонажа; по умолчанию — «стоя»

    public override void _Ready()                               // Переопределяем _Ready — вызывается один раз при появлении узла в дереве сцены
    {                                                           // Открываем тело метода _Ready
        Input.SetMouseMode(Input.MouseModeEnum.Captured);       // Захватываем мышь — курсор скрывается и «прилипает» к центру окна
        _set_ray_cast_selection();                              // Настраиваем RayCast3D (длину луча и исключение самого игрока)
    }                                                           // Закрываем тело метода _Ready

    public override void _PhysicsProcess(double delta)          // Переопределяем _PhysicsProcess — вызывается каждый физический кадр (по умолчанию 60 раз/сек)
    {                                                           // Открываем тело метода _PhysicsProcess
        _handle_movement(delta);                                     // Считываем ввод и обновляем направление движения (direction)
        MoveAndSlide();                                         // Двигаем тело с учётом коллизий (стандартный метод CharacterBody3D)

        if (lockOnEnemy != null)                                // Если игрок залочил врага (lockOnEnemy существует)
            _set_lock_on_camera();                              // Поворачиваем камеру так, чтобы она смотрела на залоченного врага
    }                                                           // Закрываем тело метода _PhysicsProcess

    public override void _Input(InputEvent @event)              // Переопределяем _Input — вызывается на каждое событие ввода (мышь, клавиатура, геймпад)
    {                                                           // Открываем тело метода _Input
        if (@event.IsActionPressed("ui_cancel"))                // Если нажата кнопка действия "ui_cancel" (обычно Esc)
            GetTree().Quit();                                   // Выходим из игры (закрываем приложение)

        if (lockOnEnemy == null)                                // Если залоченного врага нет (камера свободна)
            _handle_lookup(@event);                             // Обрабатываем вращение камеры мышью

        var eRot = EnemyRayCast.Rotation;                       // Копируем текущее вращение RayCast3D в локальную переменную (чтобы менять только нужную ось)
        eRot.Y = camera_pivot.Rotation.Y;                       // Поворачиваем RayCast по горизонтали вслед за камерой — луч смотрит туда же, куда смотрит игрок
        EnemyRayCast.Rotation = eRot;                           // Применяем изменённое вращение обратно к RayCast3D

        _check_current_enemy();                                 // Проверяем, не попал ли луч в нового врага — обновляем selectedEnemy

        if (Input.IsActionJustPressed("Target Lock") && lockOnEnemy == null && selectedEnemy != null) // Если нажат захват цели, враг ещё не залочен, но под прицелом есть враг
        {                                                       // Открываем блок if
            lockOnEnemy = selectedEnemy;                        // Запоминаем врага как залоченного
            lockOnEnemy.Call("_lock_on", true);                 // Вызываем на враге метод _lock_on(true) — враг узнаёт, что его залочили
        }                                                       // Закрываем блок if
        else if (Input.IsActionJustPressed("Target Lock") && lockOnEnemy != null) // Иначе: если нажат захват цели и враг уже залочен
        {                                                       // Открываем блок else if
            lockOnEnemy.Call("_lock_on", false);                // Вызываем на враге _lock_on(false) — снимаем подсветку залоченности
            lockOnEnemy = null;                                 // Сбрасываем ссылку на залоченного врага
        }                                                       // Закрываем блок else if

        if (direction == Vector3.Zero)                          // Если персонаж не движется (направление нулевое)
        {                                                       // Открываем блок if
            if (Input.IsActionJustPressed("Crouch"))            // Если нажата кнопка "Crouch" (присед)
            {                                                   // Открываем вложенный if
                if (pose == is_stand) pose = is_crouch;         // Если сейчас стоим — переходим в присед
                else pose = is_stand;          // Иначе (был присед) — возвращаемся в стойку
            }                                                   // Закрываем вложенный if
        }                                                       // Закрываем внешний if
    }                                                           // Закрываем тело метода _Input

    private void _check_current_enemy()                         // Приватный метод: определяет, на какого врага сейчас наведён прицел
    {                                                           // Открываем тело метода
        if (lockOnEnemy != null) return;                        // Если враг уже залочен — выходим, менять selectedEnemy не нужно

        var collider = EnemyRayCast.IsColliding() ? EnemyRayCast.GetCollider() : null; // Получаем объект, в который попал луч, если он вообще во что-то попал, иначе null

        if (collider is Node node && node.Name.ToString().Contains("Enemy")) // Если попавший объект — Node и в его имени есть слово "Enemy"
        {                                                       // Открываем блок if
            selectedEnemy = collider as Node3D;                 // Приводим collider к Node3D и сохраняем как выбранного врага
            selectedEnemy?.Call("_selected", true);             // Если selectedEnemy не null — вызываем на нём _selected(true) (подсветка)
        }                                                       // Закрываем блок if
        else                                                    // Иначе (луч не попал или попал не во врага)
        {                                                       // Открываем блок else
            selectedEnemy?.Call("_selected", false);            // Снимаем подсветку с предыдущего выбранного врага (если он был)
            selectedEnemy = null;                               // Обнуляем ссылку на выбранного врага
        }                                                       // Закрываем блок else
    }                                                           // Закрываем тело метода _check_current_enemy

    private void _handle_lookup(InputEvent @event)              // Приватный метод: вращает камеру от движения мыши (свободный обзор)
    {                                                           // Открываем тело метода
        if (@event is InputEventMouseMotion mm)                 // Если событие — движение мыши, приводим к InputEventMouseMotion как mm
        {                                                       // Открываем блок if
            var rot = camera_pivot.Rotation;                    // Копируем текущее вращение camera_pivot в локальную переменную
            rot.Y -= mm.Relative.X * mouse_sensitivity;         // Вращаем по горизонтали: сдвиг мыши по X * чувствительность (минус — чтобы мышь вправо вращала вправо)
            camera_pivot.Rotation = rot;                        // Применяем вращение по горизонтали к camera_pivot

            rot = camera_pivot.Rotation;                        // Снова копируем вращение (уже с обновлённым Y), чтобы поменять X
            rot.X -= mm.Relative.Y * mouse_sensitivity;         // Вращаем по вертикали: сдвиг мыши по Y * чувствительность (минус — стандартное инвертированное управление)
            float limitRadians = Mathf.DegToRad(cameraLimitDeg); // Переводим лимит камеры из градусов в радианы (Mathf работает в радианах)
            rot.X = Mathf.Clamp(rot.X, -limitRadians, limitRadians); // Ограничиваем наклон камеры в пределах ±limitRadians, чтобы не «перевернуть» её
            camera_pivot.Rotation = rot;                        // Применяем вращение по вертикали к camera_pivot
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода _handle_lookup

    private void _set_ray_cast_selection()                      // Приватный метод: настраивает RayCast3D для поиска врагов
    {                                                           // Открываем тело метода
        EnemyRayCast.AddException(this);                        // Добавляем самого игрока в исключения — луч не будет «попадать» в собственное тело
        EnemyRayCast.TargetPosition = new Vector3(0, 0, selection_range); // Задаём длину и направление луча: вперёд (по локальной Z) на расстояние selection_range
    }                                                           // Закрываем тело метода _set_ray_cast_selection

    private void _handle_movement(double delta)                             // Приватный метод: читает ввод и поворачивает модель персонажа в сторону движения
    {                                                           // Открываем тело метода
        var input_dir = Input.GetVector("Move Left", "Move Right", "Move Forward", "Move Backward"); // Получаем 2D-вектор ввода: X — влево/вправо, Y — вперёд/назад
        direction = (camera_3D.GlobalTransform.Basis * new Vector3(input_dir.X, 0, input_dir.Y)).Normalized(); // Преобразуем ввод в мировое направление относительно камеры и нормализуем (длина = 1)

        if (direction != Vector3.Zero)                          // Если персонаж движется
        {                                                       // Открываем блок if
            var targetAngle = Mathf.Atan2(direction.X, direction.Z); // Целевой угол поворота модели (без вычитания — CharacterBody3D не вращается)
            var pRot = player.Rotation;                         // Копируем текущее вращение модели
            float t = 1.0f - Mathf.Exp(-15.0f * (float)delta); // 15 — скорость поворота (рад/с); delta — вр
            pRot.Y = Mathf.LerpAngle(pRot.Y, targetAngle, 0.1f); // Плавно интерполируем к целевому углу
            player.Rotation = pRot;                             // Применяем
        }                                                       // Закрываем блок if                                                    // Закрываем блок if
    }                                                           // Закрываем тело метода _handle_movement

    private void _set_lock_on_camera()                          // Приватный метод: удерживает камеру направленной на залоченного врага
    {                                                           // Открываем тело метода
        camera_pivot.LookAt(lockOnEnemy.GlobalPosition);        // Поворачиваем camera_pivot так, чтобы он «смотрел» на позицию залоченного врага
        var rot = camera_pivot.Rotation;                        // Копируем вращение camera_pivot в локальную переменную
        rot.X = -0.68f;                                         // Фиксируем наклон камеры по вертикали (примерно -39°), чтобы враг был в кадре
        camera_pivot.Rotation = rot;                            // Применяем обновлённое вращение
    }                                                           // Закрываем тело метода _set_lock_on_camera
}                                                               // Закрываем тело класса Player
