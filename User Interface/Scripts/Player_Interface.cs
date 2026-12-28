using Godot;

public partial class Player_Interface : Control
{
    [Export] public Parameters_P parameters_p;
    public float stamina = 0.0f;
    public float hp = 0.0f;
    [Export] public Player player;
    [Export] public ActionGauge action_gauge;
    [Export] public StaminaBar stamina_bar;
    [Export] public HealthBar health_bar;
    [Export] public BattleSystem battle_system;
}
