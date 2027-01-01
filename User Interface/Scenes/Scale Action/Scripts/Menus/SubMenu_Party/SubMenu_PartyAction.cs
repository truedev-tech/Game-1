using Godot;

public partial class SubMenu_PartyAction : VBoxContainer
{
    [Export] public Label companion_name_label;
    [Export] public Button auto_button;
    [Export] public Button special_moves_button;
    [Export] public Button attack_priority_button;
    [Export] public SubMenu_PartySpecialMoves special_moves_menu;
    [Export] public SubMenu_PartyTargets targets_menu;

    private FriendAI _current;

    public override void _Ready()
    {
        if (auto_button != null) auto_button.Pressed += OnAutoPressed;
        if (special_moves_button != null) special_moves_button.Pressed += OnSpecialMovesPressed;
        if (attack_priority_button != null) attack_priority_button.Pressed += OnAttackPriorityPressed;
    }

    public void OpenFor(FriendAI companion)
    {
        _current = companion;
        if (companion_name_label != null && companion != null)
            companion_name_label.Text = companion.companion_name;
        CloseChildren();                                        // Сбрасываем вложенные подменю
        Visible = true;
        if (auto_button != null) auto_button.GrabFocus();
    }

    public void CloseChildren()                                 // Скрыть дочерние подменю (SpecialMoves, Targets)
    {
        if (special_moves_menu != null) special_moves_menu.Visible = false;
        if (targets_menu != null) targets_menu.Visible = false;
    }

    public bool IsActiveOrChildVisible()
    {
        if (Visible) return true;
        if (special_moves_menu != null && special_moves_menu.Visible) return true;
        if (targets_menu != null && targets_menu.Visible) return true;
        return false;
    }

    public bool HandleBack()
    {
        if (special_moves_menu != null && special_moves_menu.Visible)
        {
            special_moves_menu.Visible = false;
            Visible = true;
            if (special_moves_button != null) special_moves_button.GrabFocus();
            return true;
        }
        if (targets_menu != null && targets_menu.Visible)
        {
            targets_menu.Visible = false;
            Visible = true;
            if (attack_priority_button != null) attack_priority_button.GrabFocus();
            return true;
        }
        return false;                                           // Детей нет → SubMenu_Party закроет сам PartyAction
    }

    private void OnAutoPressed()
    {
        if (_current == null) return;
        _current.ToggleAutoMode();
        GD.Print($"[PartyAction] {_current.companion_name} auto: {_current.AutoMode}");
    }

    private void OnSpecialMovesPressed()
    {
        if (_current == null || special_moves_menu == null) return;
        Visible = false;
        special_moves_menu.OpenFor(_current);
    }

    private void OnAttackPriorityPressed()
    {
        if (_current == null || targets_menu == null) return;
        Visible = false;
        targets_menu.OpenFor(_current);
    }
}
