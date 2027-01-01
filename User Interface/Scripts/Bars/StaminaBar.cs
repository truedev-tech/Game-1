using Godot;

public partial class StaminaBar : ProgressBar
{
    private Player_Interface player_interface;

    public override void _Ready()
    {
        player_interface = GetNode<Player_Interface>("../..");
        if (player_interface == null)
        {
            GD.PushError("StaminaBar: Player_Interface не найден по пути '../..'.");
            return;
        }

        if (player_interface.stats != null)
        {
            player_interface.stats.Recalculate();
            MaxValue = player_interface.stats.MaxStamina;
            Value = MaxValue;
            player_interface.stamina = (float)Value;
        }
        else
        {
            GD.PushError("StaminaBar: player_interface.stats не назначен.");
        }
    }

    public void Spend(float amount)
    {
        Value = Mathf.Max(0.0, Value - amount);
    }

    public void AddStamina(float amount)
    {
        if (player_interface?.stats == null) return;
        Value = Mathf.Min(Value + amount, player_interface.stats.MaxStamina);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (player_interface?.stats == null) return;

        if (Input.IsActionPressed("Sprint"))
            Value -= 6.5f;

        if (Value <= player_interface.stats.MaxStamina)
        {
            if (!Input.IsActionPressed("Sprint")
                || (!Input.IsActionPressed("Crouch") && player_interface.player.direction != Vector3.Zero))
                Value += 2;
        }

        player_interface.stamina = (float)Value;
    }
}