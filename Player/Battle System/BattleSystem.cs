using Godot;                                                    // Доступ к Node, InputEvent, SignalName и т.д.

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

    public bool IsAttacking => _current_attack != null;

    public override void _Ready()                               // Вызывается один раз при добавлении узла в дерево
    {                                                           // Открываем тело метода _Ready
        if (hitbox == null)
        {
            hitbox = GetNodeOrNull<Hitbox>("Hitbox") ?? GetParent().GetNodeOrNull<Hitbox>("Hitbox");
        }
        if (player == null)                                     // Fallback: если player не назначен
        {                                                       // Открываем блок if
            var parent = GetParent();                           // Родитель BattleSystem
            if (parent is Player p) player = p;                 // Если это Player — используем его
        }                                                       // Закрываем блок if

        if (player == null)                                     // Если всё ещё null
            GD.PushError("BattleSystem: player не назначен. Назначьте Player root в инспекторе."); // Явная ошибка в консоль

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

    private void OnHitLanded(Node3D enemy, float damage)        // Обработчик сигнала HitLanded: удар попал по врагу
    {                                                           // Открываем тело метода OnHitLanded
        if (_current_attack != null && action_gauge != null)   // Если есть текущая атака И шкала действий
            action_gauge.Add(_current_attack.action_gain_on_hit); // Начисляем шкалу действий (action_gain_on_hit из AttackData)
        GD.Print($"[BattleSystem] OnHitLanded: enemy={enemy.Name}, dmg={damage}, currentAttack={_current_attack?.display_name}, gain={_current_attack?.action_gain_on_hit}");
    }                                                           // Закрываем тело метода OnHitLanded

    public override void _Input(InputEvent @event)              // Вызывается на каждое событие ввода
    {                                                           // Открываем тело метода _Input
        if (player == null) return;                             // Защита: если player не найден — выходим (не падаем)
        if (!player.weapon_drawn) return;                       // Если оружие не в руках — атаки недоступны
        if (combo_list == null) return;                         // Защита: если Combo_List не назначен — выходим

        if (@event.IsActionPressed("Attack 1") || @event.IsActionPressed("Attack 2")) // Если нажата кнопка атаки
        {                                                       // Открываем блок if
            string button = @event.IsActionPressed("Attack 1") ? "Attack 1" : "Attack 2"; // Какая именно кнопка нажата
            string input_key = GetInputKey(button);             // Полный ключ ввода (с учётом направления)
            _pending_input_key = input_key;                     // Запоминаем (буферизация — на будущее)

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
        if (attack == null) return;                             // Защита: если атака не задана — выходим

        if (attack.is_atb && action_gauge != null)              // Если атака ATB
        {                                                       // Открываем блок if
            if (!action_gauge.TrySpend(attack.action_cost))     // Пытаемся списать стоимость
                return;                                         // Если не хватило — выходим (атака не запускается)
        }                                                       // Закрываем блок if

        _current_attack = attack;                               // Запоминаем текущую атаку

        if (!string.IsNullOrEmpty(attack.anim_name) && player != null && player.AnimPlayer != null) // Если есть анимация и AnimationPlayer
            player.AnimPlayer.Play(attack.anim_name, player.player_p.custom_blend); // Запускаем анимацию с плавным переходом

        float multiplier = Mathf.Lerp(1.0f, attack.charge_damage_scale, charge_ratio); // Множитель урона от зарядки (линейно)
        if (hitbox != null)                                     // Если hitbox найден
            hitbox.Enable(attack, multiplier);                  // Включаем hitbox с этим множителем

        if (player != null && player.AnimPlayer != null)       // Если есть AnimationPlayer
            await ToSignal(player.AnimPlayer, AnimationPlayer.SignalName.AnimationFinished); // Ждём окончания анимации

        if (hitbox != null)                                     // Если hitbox найден
            hitbox.Disable();                                   // Выключаем hitbox

        _current_attack = null;                                 // Сбрасываем текущую атаку — комбо-состояние очищено
    }                                                           // Закрываем тело метода StartAttack

}                                                               // Закрываем тело класса BattleSystem
