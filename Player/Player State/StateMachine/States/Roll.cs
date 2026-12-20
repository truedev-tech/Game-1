using Godot;                                                    // Подключаем пространство имён Godot — доступ к State, Timer, Vector3 и т.д.
using System.Threading.Tasks;                                   // Подключаем пространство имён для Task — нужен для async-метода Dodge (аналог await в GDScript)

public partial class Roll : State                              // Объявляем класс Roll, наследующий State; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса Roll
    [Export] public Timer roll_timer;                           // Экспортируемая ссылка на Timer — отсчитывает кулдаун между кувырками; назначается в инспекторе

    public override void _PhysicsProcess(double delta)          // Переопределяем _PhysicsProcess — вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        bool hasDodgeCooldown = roll_timer.TimeLeft > 0;        // true, если таймер ещё тикает (кулдаун кувырка не прошёл)
        bool canDodge = !hasDodgeCooldown                       // Кувырок можно начать, если: кулдаун прошёл
                     && player.direction != Vector3.Zero        // И персонаж движется (кувырок только в движении)
                     && Input.IsActionPressed("Crouch");        // И зажата кнопка "Crouch" (кувырок по удержанию)
        float dodgeMultiplier = 1;                              // Множитель скорости: 1 в обычном состоянии, 1.5 во время кувырка

        if (canDodge)                                           // Если все условия кувырка выполнены
        {                                                       // Открываем блок if
            player.dodgeDirection = player.direction;           // Запоминаем направление кувырка — оно зафиксируется на всю длительность анимации
            _ = Dodge();                                        // Запускаем асинхронный метод Dodge; _ = отбрасываем Task, чтобы не было предупреждения о неиспользованном результате
        }                                                       // Закрываем блок if

        if (player.isDodging)                                   // Если персонаж сейчас в процессе кувырка
        {                                                       // Открываем блок if
            player.direction = player.dodgeDirection;           // Принудительно выставляем направление движения = направлению кувырка (нельзя рулить во время кувырка)
            dodgeMultiplier = 1.5f;                             // Увеличиваем скорость в 1.5 раза на время кувырка
        }                                                       // Закрываем блок if

        if (player.direction != Vector3.Zero)                   // Если персонаж движется (направление не нулевое)
        {                                                       // Открываем блок if
            var v = player.Velocity;                            // Копируем текущую скорость игрока в локальную переменную
            v.X = player.direction.X * player.player_p.speed * dodgeMultiplier; // Горизонтальная скорость по X: направление * базовая скорость * множитель кувырка
            v.Z = player.direction.Z * player.player_p.speed * dodgeMultiplier; // Горизонтальная скорость по Z: направление * базовая скорость * множитель кувырка
            player.Velocity = v;                                // Применяем изменённую скорость обратно к игроку
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода _PhysicsProcess

    private async Task Dodge()                                  // Приватный асинхронный метод: выполняет сам кувырок (анимацию + переключение флага + запуск таймера)
    {                                                           // Открываем тело метода Dodge
        player.isDodging = true;                                // Включаем флаг «персонаж в кувырке» — _PhysicsProcess начнёт фиксировать направление и ускорять движение
        player.AnimPlayer.Play("Player/Roll", -1.5f, 1.5f);     // Запускаем анимацию кувырка: скорость -1.5 (ускоренно/в обратную сторону — вероятно, для «прокрутки»), масштаб 1.5 (быстрее обычного)

        await ToSignal(player.AnimPlayer, AnimationPlayer.SignalName.AnimationFinished); // Ждём сигнал AnimationFinished от AnimationPlayer — код ниже выполнится по окончании анимации кувырка

        player.isDodging = false;                               // Выключаем флаг «персонаж в кувырке» — управление возвращается игроку
        player.dodgeDirection = Vector3.Zero;                   // Обнуляем сохранённое направление кувырка (больше не нужно)
        roll_timer.Start();                                     // Запускаем таймер кулдауна — следующий кувырок станет доступен только после его окончания
    }                                                           // Закрываем тело метода Dodge
}                                                               // Закрываем тело класса Roll