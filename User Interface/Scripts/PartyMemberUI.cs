using Godot;

public partial class PartyMemberUI : Control
{
    [Export] public Label name_label;
    [Export] public ProgressBar hp_bar;
    [Export] public ProgressBar stamina_bar;
    [Export] public ProgressBar action_bar;
    [Export] public FriendAI friend;

    public override void _Ready()
    {
        if (friend == null)
            friend = GetTree().GetFirstNodeInGroup("Friend") as FriendAI;

        if (friend == null)
        {
            GD.PushError("PartyMemberUI: Friend не найден.");
            return;
        }

        name_label.Text = friend.companion_name;

        if (friend.stats != null)
            friend.stats.Recalculate();

        hp_bar.MaxValue = friend.stats?.MaxHP ?? 100f;
        stamina_bar.MaxValue = friend.stats?.MaxStamina ?? 100f;
        action_bar.MaxValue = friend.action_gauge?.Max ?? 100f;

        hp_bar.Value = friend.CurrentHP;
        stamina_bar.Value = friend.CurrentStamina;
        action_bar.Value = friend.ActionGaugeValue;
    }

    public override void _Process(double delta)
    {
        if (friend == null) return;
        hp_bar.Value = friend.CurrentHP;
        stamina_bar.Value = friend.CurrentStamina;
        action_bar.Value = friend.ActionGaugeValue;
    }
}