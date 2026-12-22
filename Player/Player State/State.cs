using Godot;                                                    // Доступ к Node, GetParent, IsNodeReady

public partial class State : Node                              // Базовый класс состояния движения; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса State

    public bool active = false;                                 // Флаг: активно ли сейчас это состояние
    public StateMachine stateMachine;                           // Ссылка на родительский StateMachine
    public Player player;                                       // Ссылка на игрока — берётся из StateMachine.body

    public virtual bool IsLocked => false;                      // Виртуальное свойство: заблокировано ли состояние (нельзя ли переключаться из него)
                                                                // По умолчанию false — состояние не блокирует переключения
                                                                // Roll переопределит: true, пока перекат не дошёл до окна отмены

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        stateMachine = GetParent<StateMachine>();               // Получаем родителя — StateMachine
        player = stateMachine.body;                             // Берём ссылку на игрока из StateMachine
        SetActive(false);                                       // Изначально отключаем состояние — включит его только StateMachine
    }                                                           // Закрываем тело метода _Ready

    public void SetActive(bool value)                           // Включает или выключает это состояние
    {                                                           // Открываем тело метода SetActive
        if (value) Enter();                                     // Если включаем — вызываем Enter()
        else if (player != null && player.IsNodeReady()) Exit();// Если выключаем и player готов — вызываем Exit()
        SetPhysicsProcess(value);                               // Включаем/отключаем _PhysicsProcess у этого узла
        SetProcess(value);                                      // Включаем/отключаем _Process у этого узла
    }                                                           // Закрываем тело метода SetActive

    public virtual void Enter() { }                             // Виртуальный метод «вход в состояние» — потомки переопределяют
    public virtual void Exit() { }                              // Виртуальный метод «выход из состояния» — потомки переопределяют

}                                                               // Закрываем тело класса State