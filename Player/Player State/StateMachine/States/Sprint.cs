using Godot;                                                    // Подключаем пространство имён Godot — доступ к State, Vector3 и т.д.

public partial class Sprint : State                            // Объявляем класс Sprint, наследующий State; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Sprint
    public override void _PhysicsProcess(double delta)          // Переопределяем _PhysicsProcess — вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        var direction = player.direction;                       // Копируем текущее направление движения из Player в локальную переменную

        if (!player.IsOnFloor())                                // Если персонаж не на полу (в воздухе)
            player.Velocity += new Vector3(0, -player.player_p.gravity * (float)delta, 0); // Добавляем гравитацию к вертикальной скорости (берём gravity из ресурса параметров, а не из ProjectSettings — в отличие от Movement)

        var v = player.Velocity;                                // Копируем текущую скорость игрока в локальную переменную
        v.X = direction.X * player.player_p.speed * player.player_p.spint_coeffidient; // Горизонтальная скорость по X: направление * базовая скорость * множитель бега (мгновенно, без инерции)
        v.Z = direction.Z * player.player_p.speed * player.player_p.spint_coeffidient; // Горизонтальная скорость по Z: направление * базовая скорость * множитель бега (мгновенно, без инерции)
        player.Velocity = v;                                    // Применяем изменённую скорость обратно к игроку

        if (player.pose == Player.is_stand)                     // Если поза игрока — «стоя» (бег разрешён только из стойки, не из приседа/боя)
            player.AnimPlayer.Play("Player/Run");               // Запускаем анимацию бега
    }                                                           // Закрываем тело метода _PhysicsProcess
}                                                               // Закрываем тело класса Sprint