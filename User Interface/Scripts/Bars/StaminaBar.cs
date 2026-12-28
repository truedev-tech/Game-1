using Godot;

public partial class StaminaBar : ProgressBar
{
    private Player_Interface player_interface;

    public override void _Ready()
    {
        player_interface = GetNode<Player_Interface>("../..");
        Value = player_interface.parameters_p.max_stamina;
    }

    public void Spend(float amount)                             // Разовая трата стамины (вызывается из Roll.StartRoll)
    {
        Value = Mathf.Max(0.0, Value - amount);
    }

    public override void _PhysicsProcess(double delta)
    {
        player_interface.stamina = (float)Value;

        if (Input.IsActionPressed("Sprint"))
            Value -= 6.5f;

        if (Value <= player_interface.parameters_p.max_stamina)
        {
            if (!Input.IsActionPressed("Sprint")
                || (!Input.IsActionPressed("Crouch") && player_interface.player.direction != Vector3.Zero))
                Value += 2;
        }

        // Расход за Crouch УБРАН — теперь стамина тратится разово в Roll.StartRoll()
    }
}