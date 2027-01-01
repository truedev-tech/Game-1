using Godot;

public partial class ScaleActionMenu : Control
{
    public enum SubMenuKind { Main, SpecialMove, Consum, Party }

    [Export] public ScaleAction scaleAction;
    [Export] public MainMenu main_menu;
    [Export] public SubMenu_SpecialMove special_move_sub_menu;
    [Export] public SubMenu_Consum consum_sub_menu;
    [Export] public SubMenu_Party party_sub_menu;

    public override void _Ready()
    {
        // Кнопки MainMenu открывают свои подменю
        if (main_menu != null)
        {
            if (main_menu.special_move_button != null)
                main_menu.special_move_button.Pressed += () => ShowSubMenu(SubMenuKind.SpecialMove);
            if (main_menu.consum_button != null)
                main_menu.consum_button.Pressed += () => ShowSubMenu(SubMenuKind.Consum);
            if (main_menu.party_button != null)
                main_menu.party_button.Pressed += () => ShowSubMenu(SubMenuKind.Party);
        }
    }

    public void OpenMain()                                      // Открыть MainMenu (сбрасывает подменю)
    {
        ShowSubMenu(SubMenuKind.Main);
    }

    public void ShowSubMenu(SubMenuKind kind)                   // Показать одно из верхних подменю
    {
        if (main_menu != null) main_menu.Visible = (kind == SubMenuKind.Main);
        if (special_move_sub_menu != null) special_move_sub_menu.Visible = (kind == SubMenuKind.SpecialMove);
        if (consum_sub_menu != null) consum_sub_menu.Visible = (kind == SubMenuKind.Consum);
        if (party_sub_menu != null) party_sub_menu.Visible = (kind == SubMenuKind.Party);

        switch (kind)
        {
            case SubMenuKind.Main:
                main_menu?.FocusFirst();
                break;
            case SubMenuKind.SpecialMove:
                special_move_sub_menu?.Open();
                break;
            case SubMenuKind.Consum:
                consum_sub_menu?.Open();
                break;
            case SubMenuKind.Party:
                party_sub_menu?.Open();
                break;
        }
    }

    public bool HandleBack()
    {
        if (party_sub_menu != null && party_sub_menu.IsActiveOrChildVisible())
        {
            if (party_sub_menu.HandleBack())
                return true;                                        // Обработано внутри Party-уровня

            ShowSubMenu(SubMenuKind.Main);                          // Мы на списке сопартийцев → в MainMenu
            return true;
        }

        if (special_move_sub_menu != null && special_move_sub_menu.Visible)
        {
            ShowSubMenu(SubMenuKind.Main);
            return true;
        }

        if (consum_sub_menu != null && consum_sub_menu.Visible)
        {
            ShowSubMenu(SubMenuKind.Main);
            return true;
        }

        return false;                                               // MainMenu — ScaleAction закроет всё меню
    }
}
