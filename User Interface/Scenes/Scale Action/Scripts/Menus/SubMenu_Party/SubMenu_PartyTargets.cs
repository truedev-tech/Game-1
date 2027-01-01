using Godot;
using System.Collections.Generic;

public partial class SubMenu_PartyTargets : VBoxContainer
{
    [Export] public float min_distance = 3.0f;
    [Export] public float max_distance = 5.0f;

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

        if (_current == null) return;

        Vector3 origin = _current.GlobalPosition;
        foreach (var node in GetTree().GetNodesInGroup("Enemy"))
        {
            if (node is not Node3D enemy || enemy.IsQueuedForDeletion()) continue;

            float dist = origin.DistanceTo(enemy.GlobalPosition);
            if (dist < min_distance || dist > max_distance) continue;

            var btn = new Button { Text = $"{enemy.Name} ({dist:F1} м)" };
            var captured = enemy;
            btn.Pressed += () => OnTargetPressed(captured);
            AddChild(btn);
            _buttons.Add(btn);
        }
        if (_buttons.Count > 0) _buttons[0].GrabFocus();
    }

    private void OnTargetPressed(Node3D enemy)
    {
        _current?.CommandAttackTarget(enemy);               // raycast сопартийца закрепляется на враге
    }

    public void OpenFor(FriendAI companion)                     // Открыть список врагов для сопартийца
    {
        SetCompanion(companion);                                // Запомнить сопартийца
        RebuildList();                                          // Перестроить кнопки врагов (3–5 м)
        Visible = true;                                         // Показать
        if (_buttons.Count > 0) _buttons[0].GrabFocus();        // Фокус на первого врага
    }
}
