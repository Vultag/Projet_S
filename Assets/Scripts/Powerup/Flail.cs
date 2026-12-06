using UnityEngine;

public class Flail : MonoBehaviour, PowerUpInterface
{
    public RapierBody body;
    public RapierCircleShape spike_shape;

    public ulong spike_joint_handle;

    [HideInInspector]
    public PlayerNet player;

    private void Start()
    {
        gameObject.SetActive(false);
        body.gameObject.SetActive(false);
    }

    public void RestorePowerUpState(bool OnOrOff)
    {
        gameObject.SetActive(OnOrOff);
    }

    public void SavePowerUpState()
    {

    }

    public void PowerUpSelection(bool SelectOrDeselect)
    {

        if(SelectOrDeselect)
        {
            var player_pos = RapierWorld.body_get_state(RapierWorld.world, player.PlayerBody.entityHandle);
            RapierWorld.body_set_state(RapierWorld.world, body.entityHandle, new BodyStateFFI
            {
                x = player_pos.x,
                y = player_pos.y,
                rotation = 0,
                angularVelocity = 0,
                velocityX = 0,
                velocityY = 0,
            });
        }
     

        gameObject.SetActive(SelectOrDeselect);
        body.gameObject.SetActive(SelectOrDeselect);

        RapierWorld.body_set_enabled(RapierWorld.world, body.entityHandle, SelectOrDeselect);
        RapierWorld.joint_set_enabled(RapierWorld.world, spike_joint_handle, SelectOrDeselect);
    }

    public void PowerUpDisable()
    {
        gameObject.SetActive(false);
        body.gameObject.SetActive(false);

        RapierWorld.body_set_enabled(RapierWorld.world, body.entityHandle, false);
        RapierWorld.joint_set_enabled(RapierWorld.world, spike_joint_handle, false);
    }

    public void PowerUpAim(Vector2 dir)
    {

    }

    public void PowerUpAction1(Vector2 delta)
    {

    }

    public void PowerUpAction2(Vector2 delta)
    {

    }

    public void Tick(bool OnOrOff)
    {

    }
}
