using Godot;
using System.Collections.Generic;

public partial class SubMenu_Party : BoxContainer
{
    [Export] public VBoxContainer list_container;               // НОВОЕ: контейнер для динамических кнопок
    [Export] public SubMenu_PartyAction party_action_menu;      // ребёнок
    [Export] public Godot.Collections.Array<FriendAI> available_companions = new();

    private readonly List<Button> _buttons = new();

    public void Open()                                          // Открыть Party-меню (список сопартийцев)
    {
        Visible = true;                                         // Sub Menu (Party) всегда видим, пока Party активен
        if (list_container != null) list_container.Visible = true;
        if (party_action_menu != null)
        {
            party_action_menu.Visible = false;                  // Сбрасываем вложенный экран
            party_action_menu.CloseChildren();                  // И его детей
        }

        RebuildList();
        if (_buttons.Count > 0) _buttons[0].GrabFocus();
    }

    public void RebuildList()
    {
        foreach (var b in _buttons) b.QueueFree();
        _buttons.Clear();

        if (list_container == null) return;

        List<FriendAI> companions = new();
        if (available_companions != null && available_companions.Count > 0)
            foreach (var c in available_companions) if (c != null) companions.Add(c);
            else
                foreach (var node in GetTree().GetNodesInGroup("Friend"))
                    if (node is FriendAI fa) companions.Add(fa);

        foreach (var companion in companions)
        {
            var btn = new Button { Text = companion.companion_name };
            var captured = companion;
            btn.Pressed += () => OnCompanionPressed(captured);
            list_container.AddChild(btn);                       // ВАЖНО: добавляем в List Container, а не в сам SubMenu_Party
            _buttons.Add(btn);
        }
    }

    private void OnCompanionPressed(FriendAI companion)         // Клик по сопартийцу → показать PartyAction
    {
        if (party_action_menu == null) return;
        if (list_container != null) list_container.Visible = false; // Скрываем список
        party_action_menu.OpenFor(companion);                    // Показываем 3 кнопки
    }

    public bool IsActiveOrChildVisible()                        // Активен ли Party-список ИЛИ PartyAction/его дети
    {
        if (!Visible) return false;
        if (list_container != null && list_container.Visible) return true;
        if (party_action_menu != null && party_action_menu.IsActiveOrChildVisible()) return true;
        return false;
    }

    public bool HandleBack()                                    // Возврат на уровень выше внутри Party
    {
        if (party_action_menu != null && party_action_menu.IsActiveOrChildVisible())
        {
            if (party_action_menu.HandleBack())                 // Закрыли SpecialMoves/Targets → остались в PartyAction
                return true;

            // Закрываем PartyAction → возвращаемся к списку сопартийцев
            party_action_menu.Visible = false;
            party_action_menu.CloseChildren();
            if (list_container != null) list_container.Visible = true;
            if (_buttons.Count > 0) _buttons[0].GrabFocus();
            return true;
        }

        return false;                                           // Мы уже на списке → ScaleActionMenu переключит в MainMenu
    }
}
