using Godot;

public partial class Sprint : State
{
    public override void _PhysicsProcess(double delta)
    {
        var direction = player.direction;

        if (!player.IsOnFloor())
            player.Velocity += new Vector3(0, -player.player_p.gravity * (float)delta, 0);

        var v = player.Velocity;
        v.X = direction.X * player.player_p.speed * player.player_p.spint_coeffidient;
        v.Z = direction.Z * player.player_p.speed * player.player_p.spint_coeffidient;
        player.Velocity = v;

        bool attacking = player.battle_system != null && player.battle_system.IsAttacking;
        if (!attacking && player.pose == Player.is_stand)       // Анимацию бега не трогаем во время атаки
            player.AnimPlayer.Play("Player/Run");
    }
}                                                             // Закрываем тело класса Sprint