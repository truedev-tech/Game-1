using Godot;

public partial class Player_Interface : Control
{
    [Export] public float max_stamina = 1000.0f;
    public float stamina = 0.0f;
    [Export] public Player player;
    [Export] public ActionGauge action_gauge;
    [Export] public StaminaBar stamina_bar;                     // НОВОЕ: ссылка на StaminaBar, чтобы Roll мог списывать стамину
}
