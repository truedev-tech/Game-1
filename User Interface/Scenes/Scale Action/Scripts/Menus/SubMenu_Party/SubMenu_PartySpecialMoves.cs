using Godot;
using System.Collections.Generic;

public partial class SubMenu_PartySpecialMoves : VBoxContainer
{
    private FriendAI _current;
    private readonly List<Button> _buttons = new();

    public void SetCompanion(FriendAI companion)
    {
        _current = companion;
        RebuildList();
    }

    public void RebuildList()
    {
        foreach (var b in _buttons) b.QueueFree();
        _buttons.Clear();

        if (_current?.SpecialMoves == null) return;

        foreach (var move in _current.SpecialMoves)
        {
            if (move == null) continue;

            var btn = new Button
            {
                Text = $"{move.display_name} ({move.action_cost}%)",
                TooltipText = move.description,
                Disabled = _current.ActionGaugeValue < move.action_cost // не хватает шкалы
            };
            var captured = move;
            btn.Pressed += () => OnMovePressed(captured);
            AddChild(btn);
            _buttons.Add(btn);
        }
        if (_buttons.Count > 0) _buttons[0].GrabFocus();
    }

    private void OnMovePressed(SpecialMoveData move)
    {
        _current?.TryActivateSpecialMove(move);             // тратит шкалу именно этого сопартийца
        RebuildList();                                      // обновить disabled после списания
    }

    public void OpenFor(FriendAI companion)                     // Открыть список умений для конкретного сопартийца
    {
        SetCompanion(companion);                                // Запомнить, чьи умения показываем
        RebuildList();                                          // Перестроить кнопки умений
        Visible = true;                                         // Показать
        if (_buttons.Count > 0) _buttons[0].GrabFocus();        // Фокус на первую кнопку умения
    }
}
