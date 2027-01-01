using Godot;

public partial class Roll : State
{
    [Export] public Timer roll_timer;
    [Export] public float roll_duration = 0.55f;
    [Export] public float roll_distance = 3.0f;
    [Export] public float cancel_window_start = 0.40f;
    [Export] public float stamina_cost = 25.0f;                 // Разовая трата стамины за перекат

    private float _roll_timer = 0.0f;
    private bool _is_rolling = false;
    private Vector3 _roll_direction;

    public override bool IsLocked => _is_rolling && _roll_timer < cancel_window_start;

    public override void _Ready()
    {
        base._Ready();                                          // Вызываем базовый _Ready (настраивает stateMachine и player)
        if (roll_timer != null)
        {
            roll_timer.OneShot = true;                          // КРИТИЧНО: таймер должен быть одноразовым, иначе цикл
            roll_timer.Stop();                                  // На всякий случай останавливаем
        }
    }

    public bool CanRoll()
    {
        return roll_timer != null
            && roll_timer.TimeLeft <= 0
            && player != null && player.direction != Vector3.Zero;
    }

    public override void Enter()
    {
        if (!CanRoll())
        {
            _is_rolling = false;
            return;
        }
        StartRoll();
    }

    private void StartRoll()
    {
        _is_rolling = true;
        _roll_timer = 0.0f;
        _roll_direction = player.direction.Normalized();
        player.isDodging = true;
        player.dodgeDirection = _roll_direction;

        // Разовая трата стамины через StaminaBar
        if (stateMachine.player_interface != null
            && stateMachine.player_interface.stamina_bar != null)
        {
            stateMachine.player_interface.stamina_bar.Spend(stamina_cost);
        }

        player.AnimPlayer.Play("Player/Roll", player.stats.custom_blend,1.5f);
        player.AnimPlayer.Seek(0.6, true);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        if (_is_rolling)
        {
            _roll_timer += dt;

            float t = Mathf.Clamp(_roll_timer / roll_duration, 0.0f, 1.0f);
            float speed = Mathf.Lerp(roll_distance / roll_duration, 0.0f, t);
            player.Velocity = new Vector3(
                _roll_direction.X * speed,
                player.Velocity.Y,
                _roll_direction.Z * speed);

            if (_roll_timer >= roll_duration)
                EndRoll();
        }
        else
        {
            var v = player.Velocity;
            v.X = Mathf.MoveToward(v.X, 0, player.stats.base_speed);
            v.Z = Mathf.MoveToward(v.Z, 0, player.stats.base_speed);
            player.Velocity = v;
        }
    }

    private void EndRoll()
    {
        _is_rolling = false;
        player.isDodging = false;
        player.dodgeDirection = Vector3.Zero;
        roll_timer.Start();                                     // Запускает одноразовый кулдаун (OneShot = true)
    }

    public override void Exit()
    {
        if (_is_rolling)
        {
            _is_rolling = false;
            player.isDodging = false;
            player.dodgeDirection = Vector3.Zero;
        }
    }
}