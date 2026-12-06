using UnityEngine;

public class AntiGravityModule : MonoBehaviour, PowerUpInterface
{
    [HideInInspector]
    public PlayerNet player;


    public void PowerUpAction1(Vector2 delta)
    {

    }

    public void PowerUpAction2(Vector2 delta)
    {

    }

    public void PowerUpAim(Vector2 dir)
    {

    }

    public void PowerUpDisable()
    {
        gameObject.SetActive(false);
        RapierWorld.body_set_gravity_scale(RapierWorld.world, player.PlayerBody.entityHandle, 1);
        RapierWorld.body_set_gravity_scale(RapierWorld.world, player.PistonBody.entityHandle, 1);
        RapierWorld.body_set_gravity_scale(RapierWorld.world, player.CogBody.entityHandle, 1);
    }

    public void PowerUpSelection(bool SelectOrDeselect)
    {
        gameObject.SetActive(SelectOrDeselect);
        var newGravity = SelectOrDeselect ? 0 : 1;
        RapierWorld.body_set_gravity_scale(RapierWorld.world,player.PlayerBody.entityHandle, newGravity);
        RapierWorld.body_set_gravity_scale(RapierWorld.world, player.PistonBody.entityHandle, newGravity);
        RapierWorld.body_set_gravity_scale(RapierWorld.world, player.CogBody.entityHandle, newGravity);
    }

    public void RestorePowerUpState(bool OnOrOff)
    {

    }

    public void SavePowerUpState()
    {

    }

    public void Tick(bool OnOrOff)
    {

    }
}
