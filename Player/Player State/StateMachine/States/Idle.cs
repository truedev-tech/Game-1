using Godot;                                                  // Доступ к State, Vector3, Mathf

public partial class Idle : State
{
    public override void _PhysicsProcess(double delta)
    {
        if (!player.IsOnFloor())
            player.Velocity += new Vector3(0, -player.player_p.gravity * (float)delta, 0);

        var ap = player.AnimPlayer;
        bool attacking = player.battle_system != null && player.battle_system.IsAttacking; // Идёт ли сейчас атака

        if (player.weapon_drawn)
        {
            if (!attacking && ap.CurrentAnimation != "Player Battle Mode (Fighter)/Battle Idle (Boxing)") // Не перебиваем атаку
                ap.Play("Player Battle Mode (Fighter)/Battle Idle (Boxing)", player.player_p.custom_blend);
        }
        else if (player.pose == Player.is_crouch)
        {
            if (!attacking && ap.CurrentAnimation != "Player/Crouch Idle")
                ap.Play("Player/Crouch Idle", player.player_p.custom_blend);
        }
        else
        {
            if (!attacking && ap.CurrentAnimation != "Player/Idle")
                ap.Play("Player/Idle", player.player_p.custom_blend);
        }

        var v = player.Velocity;
        v.X = Mathf.MoveToward(v.X, 0, player.player_p.speed);
        v.Z = Mathf.MoveToward(v.Z, 0, player.player_p.speed);
        player.Velocity = v;
    }
}