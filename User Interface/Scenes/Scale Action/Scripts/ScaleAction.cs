using Godot;
using System;

public partial class ScaleAction : Panel
{
    [Export] public Player_Interface player_interface;
    [Export] public ScaleActionMenu scale_action_menu;
    [Export] public Panel scale_action_label;

    private bool sam_visible = false;
    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("Scale Action Menu"))
        {
            if (sam_visible == false)
            {
                scale_action_menu.Visible = true;
                scale_action_label.Visible = false;
                sam_visible = true;
                Engine.TimeScale = 0.05;
                scale_action_menu.main_menu.special_move_button.GrabFocus();
            }
            else
            {
                scale_action_menu.Visible = false;
                scale_action_label.Visible = true;
                sam_visible = false;
                Engine.TimeScale = 1.0;
            }
        }
    }
    public override void _Input(InputEvent @event)
    {
        // Открытие подменю SpecialMove (уже есть)
        if (scale_action_menu.main_menu.special_move_button.ButtonPressed)
        {
            scale_action_menu.special_move_sub_menu.Visible = true;
            scale_action_menu.main_menu.Visible = false;
            if (scale_action_menu.special_move_sub_menu.GetChildCount() > 0)
                scale_action_menu.special_move_sub_menu.GetChild<Button>(0).GrabFocus();
        }

        // Открытие подменю Consum
        if (scale_action_menu.main_menu.consum_button.ButtonPressed)
        {
            scale_action_menu.consum_sub_menu.Visible = true;
            scale_action_menu.main_menu.Visible = false;
            // Фокус на первую кнопку предмета (если список не пуст)
            if (scale_action_menu.consum_sub_menu.GetChildCount() > 0)
                scale_action_menu.consum_sub_menu.GetChild<Button>(0).GrabFocus();
        }

        // Закрытие по "Scale Action Menu Back" (уже есть)
        if (Input.IsActionJustPressed("Scale Action Menu Back"))
        {
            if (scale_action_menu.special_move_sub_menu.Visible)
            {
                scale_action_menu.special_move_sub_menu.Visible = false;
                scale_action_menu.main_menu.Visible = true;
                scale_action_menu.main_menu.consum_button.GrabFocus();
            }
            else if (scale_action_menu.consum_sub_menu.Visible) // НОВОЕ
            {
                scale_action_menu.consum_sub_menu.Visible = false;
                scale_action_menu.main_menu.Visible = true;
                scale_action_menu.main_menu.consum_button.GrabFocus();
            }
            else if (scale_action_menu.main_menu.Visible)
            {
                scale_action_menu.Visible = false;
                scale_action_label.Visible = true;
                sam_visible = false;
                Engine.TimeScale = 1.0;
            }
        }
    }
}
