using Godot;                                                    // Подключаем пространство имён Godot — доступ к State, Vector3 и т.д.

public partial class Crouch : State                            // Объявляем класс Crouch, наследующий State; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Crouch
    public override void _PhysicsProcess(double delta)          // Переопределяем _PhysicsProcess — вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        var direction = player.direction;                       // Копируем текущее направление движения из Player в локальную переменную

        if (!player.IsOnFloor())                                // Если персонаж не на полу (в воздухе)
            player.Velocity += new Vector3(0, -player.stats.gravity * (float)delta, 0); // Добавляем гравитацию к вертикальной скорости (из ресурса параметров)

        var v = player.Velocity;                                // Копируем текущую скорость игрока в локальную переменную
        v.X = direction.X * player.stats.base_speed;              // Горизонтальная скорость по X: направление * базовая скорость (присед не замедляет движение в текущей реализации)
        v.Z = direction.Z * player.stats.base_speed;              // Горизонтальная скорость по Z: направление * базовая скорость (присед не замедляет движение в текущей реализации)
        player.Velocity = v;                                    // Применяем изменённую скорость обратно к игроку

        player.AnimPlayer.Play("Player/Crouch Walk");           // Запускаем анимацию ходьбы в приседе (каждый кадр — Play идемпотентен, если анимация уже играет)
    }                                                           // Закрываем тело метода _PhysicsProcess
}                                                               // Закрываем тело класса Crouch