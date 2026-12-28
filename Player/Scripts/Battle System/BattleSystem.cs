using Godot;
using System;                                                    // Доступ к Node, InputEvent, SignalName и т.д.

public partial class BattleSystem : Node                       // Ядро боевой системы; partial обязателен для C#-скриптов Godot
{                                                               // Открываем тело класса BattleSystem

    [Export] public Player player;                              // Ссылка на игрока; назначается в инспекторе (или берётся из родителя в _Ready)
    [Export] public ActionGauge action_gauge;                   // Ссылка на шкалу действий (child of BattleSystem)
    [Export] public Hitbox hitbox;                              // Ссылка на Hitbox (child of BattleSystem)
    [Export] public Combo_List combo_list;                      // Ссылка на ресурс Combo_List.tres; назначается в инспекторе

    private AttackData _current_attack;                         // Текущая атака (runtime); null = не в атаке
    private float _charge_timer = 0.0f;                         // Накопленное время зарядки (runtime)
    private bool _is_charging = false;                          // Флаг «идёт зарядка» (runtime)
    private string _pending_input_key = "";                     // Буферизованный ключ ввода (runtime)

    // Сигнал: текущая атака изменилась (для обновления подсказок)
    public AttackData CurrentAttack => _current_attack;             // Свойство для чтения текущей атаки

    [Signal] public delegate void AttackChangedEventHandler(Variant attack); // Тип параметра — Variant

    // ── Special Move (баффы/умения) ─────────────────────────────
    private SpecialMoveData _active_special_move;               // Активное специальное умение (runtime); null = нет активного
    private float _special_move_timer = 0.0f;                   // Остаток времени действия умения (сек)

    public bool IsAttacking => _current_attack != null;         // Публичное свойство: true, пока идёт атака (Idle/Movement проверяют)

    public float DamageMultiplier => _active_special_move?.damage_multiplier ?? 1.0f;   // Множитель исходящего урона (1.0 = без баффа)
    public float DefenseMultiplier => _active_special_move?.defense_multiplier ?? 1.0f; // Множитель входящего урона (1.0 = без изменений)
    public float SpeedMultiplier => _active_special_move?.speed_multiplier ?? 1.0f;     // Множитель скорости движения (1.0 = без изменений)

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        if (player == null)                                     // Fallback: если player не назначен
        {                                                       // Открываем блок if
            var parent = GetParent();                           // Родитель BattleSystem
            if (parent is Player p) player = p;                 // Если это Player — используем его
        }                                                       // Закрываем блок if

        if (player == null)                                     // Если всё ещё null
            GD.PushError("BattleSystem: player не назначен. Назначьте Player root в инспекторе.");

        if (action_gauge == null)                               // Fallback: если шкала не назначена
            action_gauge = GetNodeOrNull<ActionGauge>("ActionGauge"); // Пробуем найти дочерний узел ActionGauge
        if (action_gauge == null)                               // Если всё ещё null
            GD.PushError("BattleSystem: action_gauge не найден. Назначьте ActionGauge в инспекторе или добавьте child ActionGauge.");

        if (hitbox == null)                                     // Fallback: если hitbox не назначен
            hitbox = GetNodeOrNull<Hitbox>("Hitbox");           // Пробуем найти дочерний узел Hitbox
        if (hitbox == null)                                     // Если всё ещё null
            GD.PushError("BattleSystem: hitbox не найден. Назначьте Hitbox в инспекторе или добавьте child Hitbox.");

        if (combo_list == null)                                 // Если Combo_List не назначен
            GD.PushError("BattleSystem: combo_list не назначен. Перетащите Combo_List.tres в инспекторе.");

        if (hitbox != null)                                     // Если hitbox найден
            hitbox.HitLanded += OnHitLanded;                    // Подписываемся на сигнал HitLanded — для начисления шкалы действий
    }                                                           // Закрываем тело метода _Ready

    public override void _PhysicsProcess(double delta)          // Вызывается каждый физический кадр
    {                                                           // Открываем тело метода _PhysicsProcess
        if (_active_special_move != null)                       // Если действует специальное умение
        {                                                       // Открываем блок if
            _special_move_timer -= (float)delta;                // Уменьшаем остаток времени на delta
            if (_special_move_timer <= 0.0f)                    // Если время вышло
            {                                                   // Открываем вложенный if
                GD.Print($"[BattleSystem] Эффект '{_active_special_move.display_name}' завершён.");
                _active_special_move = null;                    // Сбрасываем активное умение — множители вернутся к 1.0
                _special_move_timer = 0.0f;                     // Обнуляем таймер
            }                                                   // Закрываем вложенный if
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода _PhysicsProcess

    public bool TryActivateSpecialMove(SpecialMoveData move)    // Публичный метод: попытаться активировать специальное умение
    {                                                           // Открываем тело метода TryActivateSpecialMove
        if (move == null) return false;                         // Защита: если умение не передано — выходим
        if (action_gauge == null) return false;                 // Защита: если шкалы нет — выходим

        if (!action_gauge.TrySpend(move.action_cost))           // Пытаемся списать стоимость умения
            return false;                                       // Если не хватило шкалы — выходим

        _active_special_move = move;                            // Запоминаем активное умение
        _special_move_timer = move.duration;                    // Запускаем таймер на duration (0 = мгновенный эффект)

        if (move.heal_amount > 0.0f && player != null)          // Если умение лечит
        {                                                       // Открываем блок if
            // TODO: когда появится здоровье игрока — применить лечение:
            // player.Heal(move.heal_amount);
            GD.Print($"[BattleSystem] Мгновенное лечение: +{move.heal_amount} HP");
        }                                                       // Закрываем блок if

        if (!string.IsNullOrEmpty(move.anim_name) && player != null && player.AnimPlayer != null) // Если у умения есть анимация
            player.AnimPlayer.Play(move.anim_name, player.player_p.custom_blend); // Запускаем анимацию

        GD.Print($"[BattleSystem] Активирован '{move.display_name}': урон x{move.damage_multiplier}, защита x{move.defense_multiplier}, {move.duration} сек");

        if (move.duration <= 0.0f)                              // Если умение мгновенное (duration = 0)
            _active_special_move = null;                        // Сразу сбрасываем активное умение — множители не зависают

        return true;                                            // Успех
    }                                                           // Закрываем тело метода TryActivateSpecialMove

    public void InterruptAttack()                               // Прерывает текущую атаку (например, при перекате)
    {                                                           // Открываем тело метода InterruptAttack
        if (_current_attack != null)                            // Если сейчас идёт атака
        {                                                       // Открываем блок if
            if (hitbox != null) hitbox.Disable();               // Выключаем hitbox
            _current_attack = null;                             // Сбрасываем текущую атаку — IsAttacking станет false
            EmitSignal(SignalName.AttackChanged, new Variant()); // Пустой Variant
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода InterruptAttack

    private void OnHitLanded(Node3D enemy, float damage)        // Обработчик сигнала HitLanded: удар попал по врагу
    {                                                           // Открываем тело метода OnHitLanded
        if (_current_attack != null && action_gauge != null)   // Если есть текущая атака И шкала действий
            action_gauge.Add(_current_attack.action_gain_on_hit); // Начисляем шкалу действий
    }                                                           // Закрываем тело метода OnHitLanded

    public override void _Input(InputEvent @event)              // Вызывается на каждое событие ввода
    {                                                           // Открываем тело метода _Input
        if (player == null) return;                             // Защита
        if (!player.weapon_drawn) return;                       // Атаки доступны только в боевом режиме
        if (combo_list == null) return;                         // Защита

        if (@event.IsActionPressed("Attack 1") || @event.IsActionPressed("Attack 2")) // Если нажата кнопка атаки
        {                                                       // Открываем блок if
            string button = @event.IsActionPressed("Attack 1") ? "Attack 1" : "Attack 2"; // Какая именно кнопка нажата
            string input_key = GetInputKey(button);             // Полный ключ ввода (с учётом направления)
            _pending_input_key = input_key;                     // Запоминаем (буферизация)

            if (_current_attack != null)                        // Если сейчас идёт атака (мы в комбо)
            {                                                   // Открываем вложенный if
                var next = combo_list.FindNext(_current_attack, input_key); // Ищем следующий шаг комбо
                if (next != null) StartAttack(next, 1.0f);      // Если есть — запускаем
            }                                                   // Закрываем вложенный if
            else                                                // Иначе — мы не в комбо
            {                                                   // Открываем вложенный else
                var starter = combo_list.FindStarter(input_key); // Ищем стартер по ключу ввода
                if (starter != null) StartAttack(starter, 1.0f); // Если есть — запускаем
            }                                                   // Закрываем вложенный else
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода _Input

    private string GetInputKey(string button)                   // Собирает ключ ввода: кнопка + направление (если зажато)
    {                                                           // Открываем тело метода GetInputKey
        if (Input.IsActionPressed("Move Forward")) return button + "+Forward";  // Вперёд
        if (Input.IsActionPressed("Move Backward")) return button + "+Backward"; // Назад
        if (Input.IsActionPressed("Move Left")) return button + "+Left";     // Влево
        if (Input.IsActionPressed("Move Right")) return button + "+Right";    // Вправо
        return button;                                          // Без направления
    }                                                           // Закрываем тело метода GetInputKey

    public async void StartAttack(AttackData attack, float charge_ratio) // Запускает атаку; charge_ratio — доля зарядки (0..1)
    {                                                           // Открываем тело метода StartAttack
        if (attack == null) return;                             // Защита

        if (attack.is_atb && action_gauge != null)              // Если атака ATB
        {                                                       // Открываем блок if
            if (!action_gauge.TrySpend(attack.action_cost))     // Пытаемся списать стоимость
                return;                                         // Если не хватило — выходим
        }                                                       // Закрываем блок if

        _current_attack = attack;
        EmitSignal(SignalName.AttackChanged, Variant.From(attack));

        if (!string.IsNullOrEmpty(attack.anim_name) && player != null && player.AnimPlayer != null) // Если есть анимация
            player.AnimPlayer.Play(attack.anim_name, player.player_p.custom_blend); // Запускаем анимацию

        float multiplier = Mathf.Lerp(1.0f, attack.charge_damage_scale, charge_ratio); // Множитель урона от зарядки
        if (hitbox != null)                                     // Если hitbox найден
            hitbox.Enable(attack, multiplier);                  // Включаем hitbox с этим множителем

        if (player != null && player.AnimPlayer != null)       // Если есть AnimationPlayer
            await ToSignal(player.AnimPlayer, AnimationPlayer.SignalName.AnimationFinished); // Ждём окончания анимации

        if (object.ReferenceEquals(_current_attack, attack))    // Если атака не была прервана (InterruptAttack)
        {                                                       // Открываем блок if
            if (hitbox != null) hitbox.Disable();               // Выключаем hitbox
            _current_attack = null;                             // Сбрасываем текущую атаку
            EmitSignal(SignalName.AttackChanged, new Variant()); // Пустой Variant
        }                                                       // Закрываем блок if
    }                                                           // Закрываем тело метода StartAttack

    private void EmitSignal(object attackChanged, AttackData attackData)
    {
        throw new NotImplementedException();
    }
}                                                               // Закрываем тело класса BattleSystem
