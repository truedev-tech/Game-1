using Godot;                                                    // Подключаем пространство имён Godot

public partial class Movement : State                          // Класс Movement, наследующий State
{
    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {
        var direction = player.direction;                       // Текущее направление движения

        if (!player.IsOnFloor())                                // Если персонаж в воздухе
            player.Velocity += new Vector3(0, -player.player_p.gravity * (float)delta, 0); // Применяем гравитацию

        var ap = player.AnimPlayer;                             // Ссылка на AnimationPlayer
        if (direction != Vector3.Zero)                          // Если персонаж движется
        {
            if (ap.CurrentAnimation != "Player/Run")            // Если текущая анимация — не Run
            {
                ap.Play("Player/Run");                          // Запускаем анимацию бега
            }
        }

        var v = player.Velocity;                                // Копируем скорость
        v.X = direction.X * player.player_p.speed;                  // Берём скорость из Parameters_P
        v.Z = direction.Z * player.player_p.speed;                  // Берём скорость из Parameters_P
        player.Velocity = v;                                    // Применяем обратно
    }
}