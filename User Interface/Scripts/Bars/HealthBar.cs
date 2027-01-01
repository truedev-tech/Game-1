using Godot;

public partial class HealthBar : ProgressBar
{
    private Player_Interface player_interface;

    public override void _Ready()
    {
        player_interface = GetNode<Player_Interface>("../..");

        if (player_interface == null)
        {
            GD.PushError("HealthBar: Player_Interface не найден по пути '../..'.");
            return;
        }

        // Если stats ещё не пересчитан — пересчитываем
        if (player_interface.stats != null)
        {
            player_interface.stats.Recalculate();
            MaxValue = player_interface.stats.MaxHP;
            Value = MaxValue;
            player_interface.hp = (float)Value;
        }
        else
        {
            GD.PushError("HealthBar: player_interface.stats не назначен.");
        }
    }

    public void Spend(float amount)
    {
        Value = Mathf.Max(0.0, Value - amount);
        if (player_interface != null)
            player_interface.hp = (float)Value;
    }

    public void Heal(float amount)
    {
        Value = Mathf.Min(Value + amount, MaxValue);
        if (player_interface != null)
            player_interface.hp = (float)Value;
    }
}