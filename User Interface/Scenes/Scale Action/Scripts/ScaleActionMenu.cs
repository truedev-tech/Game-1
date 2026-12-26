using Godot;
using System;

public partial class ScaleActionMenu : BoxContainer
{

    #region Menus
    [Export] public MainMenu main_menu;
    [Export] public SubMenu_SpecialMove special_move_sub_menu;
    [Export] public SubMenu_Consum consum_sub_menu;
    public SubMenu_Party party_sub_menu;
    [Export] public ScaleAction scaleAction;
    #endregion

    public override void _Ready()
    {
        main_menu.Visible = true;
        
    }
}
