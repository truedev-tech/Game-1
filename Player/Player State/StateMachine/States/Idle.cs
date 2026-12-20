using Godot;                                                    // Подключаем пространство имён Godot

public partial class Idle : State                              // Класс Idle, наследующий State
{
    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {
        if (!player.IsOnFloor())                                // Если персонаж в воздухе
            player.Velocity += new Vector3(0, -player.player_p.gravity * (float)delta, 0); // Применяем гравитацию

        var ap = player.AnimPlayer;                             // Ссылка на AnimationPlayer

        if (player.pose == Player.is_stand && ap.CurrentAnimation != "Player/Idle") // Стоя, но не играет Idle
        {
            ap.Play("Player/Idle", player.player_p.custom_blend); // Запускаем Idle с плавным переходом
        }
        else if (player.pose == Player.is_crouch && ap.CurrentAnimation != "Player/Crouch Idle") // Присед, но не играет Crouch Idle
        {
            ap.Play("Player/Crouch Idle", player.player_p.custom_blend); // Запускаем Crouch Idle
        }
        else if (player.pose == Player.is_battle && ap.CurrentAnimation != "Player/Idle Battle Mode") // Боевая стойка, но не играет Idle Battle Mode
        {
            ap.Play("Player/Idle Battle Mode", player.player_p.custom_blend); // Запускаем Idle Battle Mode
        }

        var v = player.Velocity;                                // Копируем скорость
        v.X = Mathf.MoveToward(v.X, 0, player.player_p.speed);  // Плавно тормозим по X
        v.Z = Mathf.MoveToward(v.Z, 0, player.player_p.speed);  // Плавно тормозим по Z
        player.Velocity = v;                                    // Применяем обратно
    }
}