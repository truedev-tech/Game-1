using Godot;                                                    // Доступ к State, Vector3, Mathf

public partial class Idle : State                              // Состояние покоя; partial обязателен для C#-скриптов Godot
{
    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {
        if (!player.IsOnFloor())                                // Если персонаж в воздухе
            player.Velocity += new Vector3(0, -player.player_p.gravity * (float)delta, 0); // Применяем гравитацию

        var ap = player.AnimPlayer;                             // Ссылка на AnimationPlayer

        if (player.weapon_drawn)                                // ВЕТКА 1: боевой режим — проверяем ПЕРВЫМ (иначе «припадок»)
        {
            if (ap.CurrentAnimation != "Player Battle Mode (Fighter)/Battle Idle (Boxing)")
                ap.Play("Player Battle Mode (Fighter)/Battle Idle (Boxing)", player.player_p.custom_blend);
        }
        else if (player.pose == Player.is_crouch)               // ВЕТКА 2: присед вне боя
        {
            if (ap.CurrentAnimation != "Player/Crouch Idle")
                ap.Play("Player/Crouch Idle", player.player_p.custom_blend);
        }
        else                                                    // ВЕТКА 3: стойка вне боя
        {
            if (ap.CurrentAnimation != "Player/Idle")
                ap.Play("Player/Idle", player.player_p.custom_blend);
        }

        var v = player.Velocity;                                // Копируем скорость
        v.X = Mathf.MoveToward(v.X, 0, player.player_p.speed);  // Плавно тормозим по X
        v.Z = Mathf.MoveToward(v.Z, 0, player.player_p.speed);  // Плавно тормозим по Z
        player.Velocity = v;                                    // Применяем обратно
    }
}