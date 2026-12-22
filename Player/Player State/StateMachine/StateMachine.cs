using Godot;                                                    // Доступ к Node, GetParent, Input и т.д.

public partial class StateMachine : Node                       // Менеджер состояний движения; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса StateMachine

    [Export] public Player body;                                // Ссылка на игрока; назначается в инспекторе (или берётся из родителя в _Ready)
    [Export] public Player_Interface player_interface;          // Ссылка на UI-интерфейс игрока (stamina и др.); назначается в инспекторе
    [Export] public STATES initialState;                        // Начальное состояние при старте

    public enum STATES { Movement, Idle, Crouch, Sprint, Roll } // Перечисление состояний; порядок = порядок дочерних State-узлов (0=Movement, 1=Idle, 2=Crouch, 3=Sprint, 4=Roll)

    public STATES currentState;                                 // Текущее активное состояние

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        if (body == null)                                       // Fallback: если body не назначен в инспекторе
        {                                                       // Открываем блок if
            var parent = GetParent();                           // Родитель StateMachine
            if (parent is Player p) body = p;                   // Если это Player — используем его
        }                                                       // Закрываем блок if

        if (body == null)                                       // Если всё ещё null
            GD.PushError("StateMachine: body не назначен. Назначьте Player root в инспекторе."); // Явная ошибка в консоль

        if (player_interface == null)                           // Fallback для player_interface
            player_interface = GetTree().Root.FindChild("Player_Interface", true, false) as Player_Interface; // Ищем узел Player_Interface в дереве

        if (player_interface == null)                           // Если всё ещё null
            GD.PushError("StateMachine: player_interface не назначен. Назначьте Player_Interface (HUD) в инспекторе.");

        currentState = initialState;                            // Устанавливаем начальное состояние
        ((State)GetChild((int)currentState)).SetActive(true);   // Активируем соответствующий дочерний State-узел
    }                                                           // Закрываем тело метода _Ready

    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        if (body == null) return;                               // Защита: если body не найден — выходим
        if (body.animationPause) return;                        // Если анимация на паузе — состояние не меняем

        var current = (State)GetChild((int)currentState);       // Получаем текущий State-узел
        if (current.IsLocked) return;                           // Если состояние заблокировано (например, идёт перекат) — не переключаем

        if (body.direction != Vector3.Zero)                     // Если персонаж движется
        {                                                       // Открываем блок if
            if (body.pose == Player.is_stand)                   // Если поза «стоя»
            {                                                   // Открываем вложенный if
                ChangeState(STATES.Movement);                   // Переключаем на Movement

                if (Input.IsActionPressed("Sprint") && player_interface != null && player_interface.stamina != 0) // Зажат бег и есть стамина
                    ChangeState(STATES.Sprint);                 // Переключаем на Sprint

                var roll = (Roll)GetChild((int)STATES.Roll);    // Получаем Roll-состояние для проверки кулдауна
                if (Input.IsActionJustPressed("Crouch")         // Кнопка Crouch только что нажата (а не зажата)
                    && player_interface != null && player_interface.stamina != 0 // Есть стамина
                    && roll.CanRoll())                          // Кулдаун прошёл и есть направление
                    ChangeState(STATES.Roll);                   // Переключаем на Roll
            }                                                   // Закрываем вложенный if
            if (body.pose == Player.is_crouch && !body.weapon_drawn) // Если поза «присед» И мы НЕ в бою
                ChangeState(STATES.Crouch);                     // Переключаем на Crouch
        }                                                       // Закрываем блок if
        else                                                    // Иначе — персонаж стоит
        {                                                       // Открываем блок else
            ChangeState(STATES.Idle);                           // Переключаем на Idle
        }                                                       // Закрываем блок else
    }                                                           // Закрываем тело метода _PhysicsProcess

    public void ChangeState(STATES newState)                    // Переключает текущее состояние на новое
    {                                                           // Открываем тело метода ChangeState
        if (newState == currentState) return;                   // Если уже в этом состоянии — выходим

        ((State)GetChild((int)currentState)).SetActive(false);  // Деактивируем текущий State-узел
        currentState = newState;                                // Обновляем поле currentState
        ((State)GetChild((int)newState)).SetActive(true);       // Активируем новый State-узел
    }                                                           // Закрываем тело метода ChangeState

}                                                               // Закрываем тело класса StateMachine