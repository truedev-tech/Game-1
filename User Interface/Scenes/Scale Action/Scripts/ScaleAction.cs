using Godot;

public partial class ScaleAction : Panel
{
    [Export] public ScaleActionMenu scale_action_menu;          // Контейнер меню
    [Export] public Control scale_action_label;                 // Подсказка «E — Scale Action»
    [Export] public Player_Interface player_interface;
    private bool _is_open = false;                              // Открыто ли меню
    private float _saved_time_scale = 1.0f;                     // Предыдущий TimeScale

    public override void _Ready()
    {
        if (scale_action_menu != null) scale_action_menu.Visible = false;
        if (scale_action_label != null) scale_action_label.Visible = true;
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("Scale Action Menu"))     // E — открыть/закрыть
        {
            if (_is_open) CloseMenu();
            else OpenMenu();
        }
    }

    private void OpenMenu()
    {
        if (_is_open) return;
        _is_open = true;

        if (scale_action_label != null) scale_action_label.Visible = false;
        if (scale_action_menu != null)
        {
            scale_action_menu.Visible = true;
            scale_action_menu.OpenMain();                       // ScaleActionMenu сам покажет MainMenu
        }

        _saved_time_scale = (float)Engine.TimeScale;
        Engine.TimeScale = 0.0;                                 // Остановка времени
    }

    public void CloseMenu()                                     // Публичный — можно вызвать из ScaleActionMenu
    {
        if (!_is_open) return;
        _is_open = false;

        if (scale_action_menu != null) scale_action_menu.Visible = false;
        if (scale_action_label != null) scale_action_label.Visible = true;
        Engine.TimeScale = _saved_time_scale > 0.0f ? _saved_time_scale : 1.0f;
    }

    public override void _Input(InputEvent @event)
    {
        if (!_is_open) return;

        if (Input.IsActionJustPressed("Scale Action Menu Back")) // F — «назад»
        {
            bool handled = scale_action_menu != null && scale_action_menu.HandleBack();
            if (!handled)
                CloseMenu();                                    // Уже на MainMenu — закрываем всё меню
        }
    }
}
