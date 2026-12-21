using Godot;

public partial class Movement : State
{
    private float gravity = ProjectSettings.GetSetting("physics/2d/default_gravity").AsSingle();

    public override void _PhysicsProcess(double delta)
    {
        var direction = player.direction;

        if (!player.IsOnFloor())
            player.Velocity += new Vector3(0, -gravity * (float)delta, 0);

        var ap = player.AnimPlayer;
        bool attacking = player.battle_system != null && player.battle_system.IsAttacking;

        if (direction != Vector3.Zero && !attacking)           // Анимацию бега запускаем ТОЛЬКО если не атакуем
        {
            if (ap.CurrentAnimation != "Player/Run")
                ap.Play("Player/Run");
        }

        var v = player.Velocity;
        v.X = direction.X * player.player_p.speed;              // Скорость движения оставляем — персонаж может двигаться во время атаки
        v.Z = direction.Z * player.player_p.speed;
        player.Velocity = v;
    }
}