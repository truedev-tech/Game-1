using Godot;
using System;

public partial class MainMenu : BoxContainer
{
    #region Button
    [Export] public Button special_move_button;
    [Export] public Button consum_button;
    [Export] public Button party_button;
    #endregion

    public void FocusFirst()
    {
        if (special_move_button != null)
            special_move_button.GrabFocus();
        else if (consum_button != null)
            consum_button.GrabFocus();
        else if (party_button != null)
            party_button.GrabFocus();
    }
}
