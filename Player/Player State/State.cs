using Godot;                                                    // Подключаем пространство имён Godot — доступ к Node, GetParent, IsNodeReady и т.д.

public partial class State : Node                              // Объявляем базовый класс State, наследующий Node; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса State
    public bool active = false;                                 // Публичное поле-флаг: активно ли сейчас это состояние; по умолчанию false (неактивно)
    public StateMachine stateMachine;                           // Ссылка на родительский StateMachine — «менеджер» всех состояний
    public Player player;                                       // Ссылка на игрока (CharacterBody3D) — нужна, чтобы State мог менять velocity, pose, проигрывать анимации и т.д.

    public override void _Ready()                               // Переопределяем _Ready — вызывается один раз при добавлении узла в дерево сцены
    {                                                           // Открываем тело метода _Ready
        stateMachine = GetParent<StateMachine>();               // Получаем родителя этого State-узла и приводим его к типу StateMachine (предполагается, что родитель — именно StateMachine)
        player = stateMachine.body;                             // Берём ссылку на тело игрока из StateMachine — это единственный «источник правды» о персонаже
        SetActive(false);                                       // Изначально отключаем состояние: _Enter не вызывается, физика/процесс отключены; включит его только StateMachine
    }                                                           // Закрываем тело метода _Ready

    public void SetActive(bool value)                           // Публичный метод: включает или выключает это состояние; используется StateMachine при смене состояний
    {                                                           // Открываем тело метода SetActive
        if (value) Enter();                                     // Если включаем состояние — вызываем метод Enter() (в базовом классе он пустой, потомки переопределяют)
        else if (player != null && player.IsNodeReady()) Exit();// Если выключаем, но только когда игрок уже готов (чтобы не вызывать Exit до _Ready и не получить null-reference); вызываем Exit()
        SetPhysicsProcess(value);                               // Включаем/отключаем _PhysicsProcess у этого узла — неактивное состояние не должно тратить кадры на физику
        SetProcess(value);                                      // Включаем/отключаем _Process у этого узла — аналогично для кадрового обновления
    }                                                           // Закрываем тело метода SetActive

    public virtual void Enter() { }                             // Виртуальный метод «вход в состояние»; пустое тело — потомки переопределяют его через override; virtual позволяет переопределение
    public virtual void Exit() { }                              // Виртуальный метод «выход из состояния»; пустое тело — потомки переопределяют его через override
}                                                               // Закрываем тело класса State