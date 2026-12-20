using Godot;                                                    // Подключаем пространство имён Godot

public partial class StateMachine : Node                       // Класс StateMachine, наследующий Node
{
    [Export] public Player body;                                // Ссылка на игрока
    [Export] public Player_Interface player_interface;          // Ссылка на UI-интерфейс игрока (stamina и др.)
    [Export] public STATES initialState;                        // Начальное состояние при старте

    public enum STATES { Movement, Idle, Crouch, Sprint, Roll } // Перечисление состояний БЕЗ Battle; порядок = порядок дочерних State-узлов (0=Movement, 1=Idle, 2=Crouch, 3=Sprint, 4=Roll)

    public STATES currentState;                                 // Текущее активное состояние

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {
        currentState = initialState;                            // Устанавливаем начальное состояние
        ((State)GetChild((int)currentState)).SetActive(true);   // Активируем соответствующий дочерний State-узел
    }

    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {
        if (body.animationPause) return;                        // Если анимация на паузе — состояние не меняем

        if (body.direction != Vector3.Zero)                     // Если персонаж движется
        {
            if (body.pose == Player.is_stand)                   // Если поза «стоя»
            {
                ChangeState(STATES.Movement);                   // Переключаем на Movement

                if (Input.IsActionPressed("Sprint") && player_interface.stamina != 0) // Зажат бег и есть стамина
                    ChangeState(STATES.Sprint);                 // Переключаем на Sprint
                if (Input.IsActionPressed("Crouch") && player_interface.stamina != 0) // Зажат присед и есть стамина
                    ChangeState(STATES.Roll);                   // Переключаем на Roll
            }
            if (body.pose == Player.is_crouch) ChangeState(STATES.Crouch); // Если поза «присед» — переключаем на Crouch
        }
        else                                                    // Иначе — персонаж стоит
        {
            ChangeState(STATES.Idle);                           // Переключаем на Idle
        }
    }

    public void ChangeState(STATES newState)                    // Переключает текущее состояние на новое
    {
        if (newState == currentState) return;                   // Если уже в этом состоянии — выходим

        ((State)GetChild((int)currentState)).SetActive(false);  // Деактивируем текущий State-узел
        currentState = newState;                                // Обновляем поле currentState
        ((State)GetChild((int)newState)).SetActive(true);       // Активируем новый State-узел
    }
}